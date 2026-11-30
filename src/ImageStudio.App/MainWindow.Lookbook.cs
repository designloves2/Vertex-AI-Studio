using ImageStudio.Core;
using ImageStudio.Core.Lookbook;
using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace ImageStudio.App;

/// <summary>
/// Lookbook mode (port of AI LOOKBOOK STUDIO v8.0): cut selection, 12 asset slots, output/studio settings,
/// and a 4x2 result grid with edit / regenerate / confirm / JSON / save. Generation goes through the embedded proxy.
/// </summary>
public sealed partial class MainWindow
{
    LookbookState _lb = new();
    LookbookService? _lbService;
    string LbDir => Path.Combine(_paths.Root, "lookbook");
    string LbStatePath => Path.Combine(_paths.Root, "lookbook.json");

    sealed class Pending
    {
        public string Id = Guid.NewGuid().ToString("N");
        public ShotAngle Angle;
        public string Action = "generate";   // generate | regen | edit
        public CancellationTokenSource Cts = new();
        public FailureReport.Report? Failure;   // set when the shot failed: the card stays and shows why
        public Func<Task>? Retry;
    }
    readonly List<Pending> _lbPending = new();
    readonly Dictionary<string, FailureReport.Report> _lbCardErrors = new();   // regen/edit failures on existing cards
    readonly Dictionary<string, string> _lbEditPrompts = new();
    readonly Dictionary<string, long> _lbCardSeeds = new();
    readonly HashSet<string> _lbBusy = new();   // result ids being edited / regenerated
    Microsoft.UI.Dispatching.DispatcherQueueTimer? _lbSaveTimer;

    static readonly Windows.UI.Color Teal = Windows.UI.Color.FromArgb(255, 0x4F, 0xD1, 0xC5);
    static readonly Windows.UI.Color Pink = Windows.UI.Color.FromArgb(255, 0xF4, 0x72, 0xB6);
    static readonly Windows.UI.Color Purple = Windows.UI.Color.FromArgb(255, 0xA7, 0x8B, 0xFA);
    static readonly Windows.UI.Color Green = Windows.UI.Color.FromArgb(255, 0x6C, 0xCB, 0x5F);

    // =====================================================================
    // Mode switch
    // =====================================================================

    void InitLookbook()
    {
        if (!AppEdition.HasLookbook) return;
        ModeSwitch.Visibility = Visibility.Visible;
        ModeImageButton.SizeChanged += (_, _) => UpdateTitleBarRegions();
        ModeLookbookButton.SizeChanged += (_, _) => UpdateTitleBarRegions();
        Directory.CreateDirectory(Path.Combine(LbDir, "assets"));
        Directory.CreateDirectory(Path.Combine(LbDir, "backgrounds"));
        _lb = LookbookState.Load(LbStatePath);
        _lb.Results.RemoveAll(r => !File.Exists(r.ImagePath));
        if (_lb.Settings.BackgroundImage == null && DefaultBackgrounds().FirstOrDefault() is { } bg) _lb.Settings.BackgroundImage = bg;
        _lbService = new LookbookService(() => _client);
        LookbookService.Resize = ImageUtil.ResizeForUpload;
        _lbSaveTimer = DispatcherQueue.CreateTimer();
        _lbSaveTimer.Interval = TimeSpan.FromMilliseconds(600);
        _lbSaveTimer.IsRepeating = false;
        _lbSaveTimer.Tick += (_, _) => SaveLookbook();
        LbSideColumn.Width = new GridLength(Math.Clamp(_lb.SidebarWidth, 400, 900));
        HookSidebarGrip();
        BuildLookbookSidebar();
        RenderLookbookResults();
        SetMode(_s.LastMode == "lookbook");
    }

    void ModeImage_Click(object sender, RoutedEventArgs e) => SetMode(false);
    void ModeLookbook_Click(object sender, RoutedEventArgs e) => SetMode(true);

    void SetMode(bool lookbook)
    {
        if (!AppEdition.HasLookbook) lookbook = false;
        ModeImageButton.IsChecked = !lookbook;
        ModeLookbookButton.IsChecked = lookbook;
        LookbookPage.Visibility = lookbook ? Visibility.Visible : Visibility.Collapsed;
        PanelToggleButton.Visibility = lookbook ? Visibility.Collapsed : Visibility.Visible;
        _s.LastMode = lookbook ? "lookbook" : "image";
        SaveSettings();
        UpdateTitleBarRegions();
    }

    void SaveLookbookSoon() { _lbSaveTimer?.Stop(); _lbSaveTimer?.Start(); }

    void SaveLookbook()
    {
        try { _lb.Save(LbStatePath); } catch { }
    }

    IEnumerable<string> DefaultBackgrounds()
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "Assets", "Lookbook", "BG");
        var custom = Path.Combine(LbDir, "backgrounds");
        foreach (var dir in new[] { bundled, custom })
            if (Directory.Exists(dir))
                foreach (var f in Directory.GetFiles(dir).Where(f => ImageUtil.ImageExtensions.Contains(Path.GetExtension(f).ToLowerInvariant())).OrderBy(f => f))
                    yield return f;
    }

    // =====================================================================
    // Sidebar
    // =====================================================================

    StackPanel? _lbSlotsHost;
    TextBlock? _lbStudioSummary;
    Border? _lbStudioSwatch;

    void BuildLookbookSidebar()
    {
        LbSide.Children.Clear();
        LbSide.Children.Add(CutsCard());
        LbSide.Children.Add(AssetsCard());
        LbSide.Children.Add(OutputCard());
        UpdateStartButton();
    }

    Border LbCard(string title, UIElement body, UIElement? headerRight = null, bool? open = null, Action<bool>? onToggle = null)
    {
        var head = new Grid { Padding = new Thickness(12, 9, 12, 9) };
        var t = new TextBlock { Text = title, Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"], FontSize = 13 };
        head.Children.Add(t);
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right };
        if (headerRight != null) right.Children.Add(headerRight);
        var bodyHost = new Border { Child = body, Padding = new Thickness(12, 0, 12, 12) };
        if (open is bool isOpen)
        {
            var chevron = new Button { Style = Res("IconButton"), Width = 28, Height = 28, Content = new FontIcon { Glyph = isOpen ? "" : "", FontSize = 11 } };
            bodyHost.Visibility = isOpen ? Visibility.Visible : Visibility.Collapsed;
            chevron.Click += (_, _) =>
            {
                var now = bodyHost.Visibility != Visibility.Visible;
                bodyHost.Visibility = now ? Visibility.Visible : Visibility.Collapsed;
                ((FontIcon)chevron.Content).Glyph = now ? "" : "";
                onToggle?.Invoke(now);
            };
            right.Children.Add(chevron);
        }
        head.Children.Add(right);
        var sp = new StackPanel();
        sp.Children.Add(head);
        sp.Children.Add(bodyHost);
        return new Border { Style = Res("CardStyle"), Padding = new Thickness(0), Child = sp };
    }

    int OccupiedCount => _lb.Results.Count + _lbPending.Count;

    UIElement CutsCard()
    {
        var body = new StackPanel { Spacing = 6 };
        void Group(string title, Windows.UI.Color color, ShotAngle[] angles)
        {
            body.Children.Add(new TextBlock { Text = title, FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(color), Margin = new Thickness(0, 4, 0, 0) });
            var g = new Grid { ColumnSpacing = 5 };
            for (int i = 0; i < 4; i++) g.ColumnDefinitions.Add(new ColumnDefinition());
            for (int i = 0; i < angles.Length; i++)
            {
                var a = angles[i];
                var on = _lb.Selected.Contains(a);
                var b = new ToggleButton
                {
                    Content = AngleLabel(a), IsChecked = on, HorizontalAlignment = HorizontalAlignment.Stretch, FontSize = 12, Padding = new Thickness(0, 6, 0, 7),
                    BorderBrush = on ? new SolidColorBrush(color) : null,
                };
                b.Click += (_, _) =>
                {
                    if (_lb.Selected.Contains(a)) _lb.Selected.Remove(a);
                    else if (OccupiedCount + _lb.Selected.Count < 8) _lb.Selected.Add(a);
                    SaveLookbookSoon();
                    BuildLookbookSidebar();
                };
                Grid.SetColumn(b, i);
                g.Children.Add(b);
            }
            body.Children.Add(g);
        }
        Group(L.T("전신 FULL BODY"), Teal, LookbookCatalog.FullBody);
        Group(L.T("클로즈업 CLOSE-UP"), Pink, LookbookCatalog.CloseUps);

        var all = new Button { Content = _lb.Selected.Count > 0 ? L.T("전체 해제") : L.T("전체 선택"), FontSize = 11, Padding = new Thickness(8, 2, 8, 3) };
        all.Click += (_, _) =>
        {
            if (_lb.Selected.Count > 0) _lb.Selected.Clear();
            else _lb.Selected = LookbookCatalog.FullBody.Concat(LookbookCatalog.CloseUps).Take(Math.Max(0, 8 - OccupiedCount)).ToList();
            SaveLookbookSoon();
            BuildLookbookSidebar();
        };
        return LbCard(L.T("1. 촬영 컷 선택"), body, all);
    }

    const char CR = (char)13, LF = (char)10;
    static string ToBox(string? t) => (t ?? "").Replace($"{CR}{LF}", $"{LF}").Replace(LF, CR);
    static string FromBox(string t) => t.Replace($"{CR}{LF}", $"{LF}").Replace(CR, LF);

    static string AngleLabel(ShotAngle a) => L.T(LookbookCatalog.AngleKo(a));

    UIElement AssetsCard()
    {
        var body = new StackPanel { Spacing = 8 };
        _lbSlotsHost = new StackPanel();
        body.Children.Add(_lbSlotsHost);
        RenderSlots();

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        var bulk = new Button { Content = L.T("📁 일괄 업로드 (1.jpg ~ 12.jpg)") };
        ToolTipService.SetToolTip(bulk, L.T("파일 이름이 슬롯 번호(1~12)인 이미지들을 한 번에 넣습니다. 이 카드에 끌어다 놓아도 됩니다."));
        bulk.Click += async (_, _) =>
        {
            var picker = new FileOpenPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
            foreach (var ext in ImageUtil.ImageExtensions) picker.FileTypeFilter.Add(ext);
            var files = await picker.PickMultipleFilesAsync();
            if (files != null && files.Count > 0) BulkAssign(files.Select(f => f.Path));
        };
        var clear = new Button { Content = L.T("모두 비우기") };
        clear.Click += (_, _) => { _lb.Inputs.Clear(); SaveLookbookSoon(); RenderSlots(); };
        actions.Children.Add(bulk);
        actions.Children.Add(clear);
        body.Children.Add(actions);

        body.Children.Add(new TextBlock { Text = L.T("추가 요청"), Style = Res("RowLabel"), Margin = new Thickness(0, 4, 0, 0) });
        var extra = new TextBox
        {
            Text = ToBox(_lb.Settings.AdditionalPrompt), AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            PlaceholderText = L.T("예) 밝은 미소, 한 손은 주머니에"),
        };
        extra.TextChanged += (_, _) => { _lb.Settings.AdditionalPrompt = FromBox(extra.Text); SaveLookbookSoon(); };
        body.Children.Add(Resizable(extra, _lb.AdditionalPromptHeight, h => { _lb.AdditionalPromptHeight = h; SaveLookbookSoon(); }));

        var memoHead = new Grid { Margin = new Thickness(0, 4, 0, 0) };
        memoHead.Children.Add(new TextBlock { Text = L.T("프롬프트 메모 (자동 저장)"), Style = Res("RowLabel") });
        var memoBtns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Right };
        // WinUI TextBox lines are separated by CR; LF-only text shows only the first line.
        var memo = new TextBox { Text = ToBox(_lb.Memo), AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, FontSize = 12 };
        memo.TextChanged += (_, _) => { _lb.Memo = FromBox(memo.Text); SaveLookbookSoon(); };
        Button Small(string text, Func<Task> act) { var b = new Button { Content = text, FontSize = 11, Padding = new Thickness(7, 2, 7, 3) }; b.Click += async (_, _) => await act(); return b; }
        memoBtns.Children.Add(Small(L.T("기본값"), async () =>
        {
            if (await Confirm(L.T("기본 메모 불러오기"), L.T("지금 메모를 기본 메모로 바꿉니다."), L.T("바꾸기"))) memo.Text = ToBox(LookbookTexts.SavedMemo);
        }));
        memoBtns.Children.Add(Small(L.T("TXT 가져오기"), async () =>
        {
            var picker = new FileOpenPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
            picker.FileTypeFilter.Add(".txt");
            if (await picker.PickSingleFileAsync() is { } f) memo.Text = ToBox(await File.ReadAllTextAsync(f.Path));
        }));
        memoBtns.Children.Add(Small(L.T("TXT 내보내기"), async () =>
        {
            var picker = new FileSavePicker { SuggestedFileName = $"lookbook_memo_{DateTime.Now:yyyyMMdd_HHmmss}" };
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
            picker.FileTypeChoices.Add("Text", new List<string> { ".txt" });
            if (await picker.PickSaveFileAsync() is { } f) await File.WriteAllTextAsync(f.Path, FromBox(memo.Text));
        }));
        memoHead.Children.Add(memoBtns);
        body.Children.Add(memoHead);
        body.Children.Add(Resizable(memo, _lb.MemoHeight, h => { _lb.MemoHeight = h; SaveLookbookSoon(); }));

        var card = LbCard(L.T("2. 에셋 업로드"), body, null, _lb.AssetsOpen, v => { _lb.AssetsOpen = v; SaveLookbookSoon(); });
        card.AllowDrop = true;
        card.DragOver += (_, e) => { if (e.DataView.Contains(StandardDataFormats.StorageItems)) e.AcceptedOperation = DataPackageOperation.Copy; };
        card.Drop += async (_, e) =>
        {
            if (!e.DataView.Contains(StandardDataFormats.StorageItems)) return;
            var items = await e.DataView.GetStorageItemsAsync();
            BulkAssign(items.OfType<StorageFile>().Select(f => f.Path));
        };
        return card;
    }

    /// <summary>A text box whose height the user drags from the bottom-right grip; the height is remembered.</summary>
    FrameworkElement Resizable(TextBox box, double height, Action<double> onHeight)
    {
        box.Height = Math.Max(60, height);
        ScrollViewer.SetVerticalScrollBarVisibility(box, ScrollBarVisibility.Auto);
        var grip = new Border
        {
            Width = 14, Height = 14, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 2, 2), Background = new SolidColorBrush(Colors.Transparent),
            Child = new FontIcon { Glyph = "", FontSize = 9, Opacity = 0.6, Rotation = 45 },
        };
        double startY = 0, startH = 0;
        bool drag = false;
        grip.PointerPressed += (_, e) => { drag = true; startY = e.GetCurrentPoint(null).Position.Y; startH = box.Height; grip.CapturePointer(e.Pointer); e.Handled = true; };
        grip.PointerMoved += (_, e) => { if (!drag) return; box.Height = Math.Clamp(startH + e.GetCurrentPoint(null).Position.Y - startY, 60, 800); e.Handled = true; };
        grip.PointerReleased += (_, e) => { if (!drag) return; drag = false; grip.ReleasePointerCapture(e.Pointer); onHeight(box.Height); };
        var g = new Grid();
        g.Children.Add(box);
        g.Children.Add(grip);
        return g;
    }

    void BulkAssign(IEnumerable<string> paths)
    {
        int n = 0;
        foreach (var p in paths)
            if (LookbookCatalog.SlotFromFileName(p) is InputSlot slot && ImageUtil.ImageExtensions.Contains(Path.GetExtension(p).ToLowerInvariant()))
            { SetSlot(slot, p, render: false); n++; }
        if (n == 0) ShowBanner(L.T("매칭되는 이미지가 없습니다"), L.T("파일 이름이 1.jpg, 2.png … 12.jpg 처럼 슬롯 번호여야 합니다."), InfoBarSeverity.Warning);
        RenderSlots();
    }

    /// <summary>Copies the asset into the lookbook data folder so moving the original does not break the session.</summary>
    void SetSlot(InputSlot slot, string source, bool render = true)
    {
        try
        {
            // A new file name each time: the image control caches by URI, so reusing "Face.jpg" kept showing the old picture.
            foreach (var old in Directory.GetFiles(Path.Combine(LbDir, "assets"), slot + ".*")
                         .Concat(Directory.GetFiles(Path.Combine(LbDir, "assets"), slot + "_*")))
                try { File.Delete(old); } catch (IOException) { }
            var dest = Path.Combine(LbDir, "assets", $"{slot}_{DateTime.Now:HHmmssfff}{Path.GetExtension(source).ToLowerInvariant()}");
            File.Copy(source, dest, true);
            _lb.Inputs[slot] = dest;
            SaveLookbookSoon();
        }
        catch (Exception ex) { ShowBanner(L.T("첨부 실패"), ex.Message, InfoBarSeverity.Error); }
        if (render) RenderSlots();
    }

    void RenderSlots()
    {
        if (_lbSlotsHost == null) return;
        _lbSlotsHost.Children.Clear();
        var g = new Grid { ColumnSpacing = 7, RowSpacing = 7 };
        for (int i = 0; i < 4; i++) g.ColumnDefinitions.Add(new ColumnDefinition());
        for (int r = 0; r < 3; r++) g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var slots = LookbookCatalog.Slots;
        for (int i = 0; i < slots.Length; i++)
        {
            var tile = SlotTile(slots[i].Slot);
            Grid.SetRow(tile, i / 4);
            Grid.SetColumn(tile, i % 4);
            g.Children.Add(tile);
        }
        _lbSlotsHost.Children.Add(g);
        UpdateStartButton();
    }

    FrameworkElement SlotTile(InputSlot slot)
    {
        var has = _lb.Inputs.TryGetValue(slot, out var path) && File.Exists(path);
        var hl = LookbookCatalog.SlotHighlight(slot, _lb.Selected);
        var hlColor = hl switch { LookbookCatalog.Highlight.Front => Teal, LookbookCatalog.Highlight.Back => Pink, LookbookCatalog.Highlight.Both => Purple, _ => (Windows.UI.Color?)null };
        var grid = new Grid { Height = 118, CornerRadius = new CornerRadius(8), Background = ThemeBrush("CardBackgroundFillColorSecondaryBrush") };
        // ImageBrush crops UniformToFill around the center; an Image element crops from the top-left.
        if (has) grid.Children.Add(new Border { Background = new ImageBrush { ImageSource = LoadBitmap(path!, 240), Stretch = Stretch.UniformToFill, AlignmentX = AlignmentX.Center, AlignmentY = AlignmentY.Center } });
        else grid.Children.Add(new FontIcon { Glyph = "", FontSize = 18, Opacity = 0.4, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        var label = new Border
        {
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(150, 0, 0, 0)), VerticalAlignment = VerticalAlignment.Bottom, Padding = new Thickness(5, 3, 5, 3),
            Child = new TextBlock { Text = L.T(LookbookCatalog.PromptLabel(slot)), FontSize = 10.5, Foreground = new SolidColorBrush(Colors.White), TextTrimming = TextTrimming.CharacterEllipsis },
        };
        grid.Children.Add(label);
        if (has)
        {
            var x = new Button
            {
                Content = new FontIcon { Glyph = "", FontSize = 9, Foreground = new SolidColorBrush(Colors.White) }, Width = 22, Height = 22, Padding = new Thickness(0), CornerRadius = new CornerRadius(11),
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(190, 0, 0, 0)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(120, 255, 255, 255)), BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(4),
            };
            // Dark disc + white glyph so the clear button stays visible on light photos.
            x.Resources["ButtonBackgroundPointerOver"] = new SolidColorBrush(Windows.UI.Color.FromArgb(230, 0xE5, 0x48, 0x4D));
            x.Resources["ButtonBackgroundPressed"] = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0xC0, 0x30, 0x35));
            x.Resources["ButtonForegroundPointerOver"] = new SolidColorBrush(Colors.White);
            x.Click += (_, _) => { _lb.Inputs.Remove(slot); SaveLookbookSoon(); RenderSlots(); };
            grid.Children.Add(x);
        }
        var border = new Border
        {
            Child = grid, CornerRadius = new CornerRadius(9),
            BorderThickness = new Thickness(hlColor != null ? 2 : 1),
            BorderBrush = hlColor is { } c ? new SolidColorBrush(c) : ThemeBrush("CardStrokeColorDefaultBrush"),
            AllowDrop = true,
        };
        ToolTipService.SetToolTip(border, L.T("클릭: 이미지 선택 · 더블클릭: 크게 보기 · 끌어다 놓기 가능"));
        border.Tapped += async (_, e) =>
        {
            if (e.OriginalSource is FrameworkElement fe && fe.Parent is Button) return;
            await PickSlotFile(slot);
        };
        border.DoubleTapped += (_, e) =>
        {
            if (has) { e.Handled = true; OpenPreview(new List<ImageRef> { new() { Id = slot.ToString(), Path = path! } }, new ImageRef { Id = slot.ToString(), Path = path! }); }
        };
        border.DragOver += (_, e) => { if (e.DataView.Contains(StandardDataFormats.StorageItems)) { e.AcceptedOperation = DataPackageOperation.Copy; e.Handled = true; } };
        border.Drop += async (_, e) =>
        {
            e.Handled = true;
            if (!e.DataView.Contains(StandardDataFormats.StorageItems)) return;
            var f = (await e.DataView.GetStorageItemsAsync()).OfType<StorageFile>().FirstOrDefault(f => ImageUtil.ImageExtensions.Contains(Path.GetExtension(f.Path).ToLowerInvariant()));
            if (f != null) SetSlot(slot, f.Path);
        };
        return border;
    }

    async Task PickSlotFile(InputSlot slot)
    {
        var picker = new FileOpenPicker();
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
        foreach (var ext in ImageUtil.ImageExtensions) picker.FileTypeFilter.Add(ext);
        if (await picker.PickSingleFileAsync() is { } f) SetSlot(slot, f.Path);
    }

    UIElement OutputCard()
    {
        var s = _lb.Settings;
        var body = new StackPanel();

        var models = _imageModels.Count > 0 ? _imageModels.ToList() : new List<string> { s.Model };
        if (!models.Contains(s.Model)) models.Insert(0, s.Model);
        var mc = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var m in models) mc.Items.Add(new ComboBoxItem { Content = ModelCatalog.Label(m), Tag = m });
        mc.SelectedIndex = models.IndexOf(s.Model);
        mc.SelectionChanged += (_, _) =>
        {
            if (mc.SelectedItem is not ComboBoxItem { Tag: string id }) return;
            s.Model = id;
            // Original: switching models resets the ratio (2.5 Flash 3:4, others 2:3).
            s.AspectRatio = LookbookCatalog.IsLegacyModel(id) ? "3:4" : "2:3";
            SaveLookbookSoon();
            BuildLookbookSidebar();
        };
        body.Children.Add(new TextBlock { Text = L.T("모델"), Style = Res("RowLabel"), Margin = new Thickness(0, 2, 0, 4) });
        body.Children.Add(mc);

        Row(body, L.T("Google 검색"), Toggle(s.UseSearch, v => { s.UseSearch = v; SaveLookbookSoon(); }));

        var ratios = new[] { "1:1", "2:3", "3:2", "3:4", "4:3", "4:5", "5:4", "9:16", "16:9", "21:9" };
        var rg = new Grid { ColumnSpacing = 4, RowSpacing = 4, Margin = new Thickness(0, 2, 0, 4) };
        for (int i = 0; i < 5; i++) rg.ColumnDefinitions.Add(new ColumnDefinition());
        rg.RowDefinitions.Add(new RowDefinition()); rg.RowDefinitions.Add(new RowDefinition());
        var ratioButtons = new List<ToggleButton>();
        for (int i = 0; i < ratios.Length; i++)
        {
            var r = ratios[i];
            var b = new ToggleButton { Content = r, IsChecked = s.AspectRatio == r, HorizontalAlignment = HorizontalAlignment.Stretch, FontSize = 12, Padding = new Thickness(0, 4, 0, 5) };
            b.Click += (_, _) => { s.AspectRatio = r; foreach (var o in ratioButtons) o.IsChecked = o == b; SaveLookbookSoon(); };
            ratioButtons.Add(b);
            Grid.SetRow(b, i / 5); Grid.SetColumn(b, i % 5);
            rg.Children.Add(b);
        }
        body.Children.Add(new TextBlock { Text = L.T("비율"), Style = Res("RowLabel"), Margin = new Thickness(0, 6, 0, 4) });
        body.Children.Add(rg);

        var res = new[] { "1K", "2K", "4K" };
        Row(body, L.T("해상도"), Seg(res, Math.Max(0, Array.IndexOf(res, s.Resolution)), i => { s.Resolution = res[i]; SaveLookbookSoon(); }));
        var batches = new[] { 1, 2, 4, 8 };
        Row(body, L.T("동시 생성"), Seg(batches.Select(b => b.ToString()).ToArray(), Math.Max(0, Array.IndexOf(batches, _lb.BatchSize)), i => { _lb.BatchSize = batches[i]; SaveLookbookSoon(); }));

        var seedBox = new NumberBox { Value = _lb.Seed, Minimum = 0, Maximum = int.MaxValue, Width = 140, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Hidden };
        seedBox.ValueChanged += (_, e) => { if (!double.IsNaN(e.NewValue)) { _lb.Seed = (long)e.NewValue; SaveLookbookSoon(); } };
        var dice = new Button { Content = "🎲" };
        ToolTipService.SetToolTip(dice, L.T("시드 번호만 새로 생성"));
        dice.Click += (_, _) => seedBox.Value = Random.Shared.Next(1, 1_000_000);
        var seedRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        seedRow.Children.Add(seedBox);
        seedRow.Children.Add(dice);
        Row(body, L.T("세션 시드"), seedRow);

        body.Children.Add(new TextBlock { Text = L.T("스튜디오 환경"), Style = Res("RowLabel"), Margin = new Thickness(0, 6, 0, 4) });
        var studio = new Grid { ColumnSpacing = 10, Padding = new Thickness(8), CornerRadius = new CornerRadius(8), Background = ThemeBrush("CardBackgroundFillColorSecondaryBrush") };
        studio.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        studio.ColumnDefinitions.Add(new ColumnDefinition());
        studio.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _lbStudioSwatch = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), BorderBrush = ThemeBrush("CardStrokeColorDefaultBrush") };
        _lbStudioSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, FontSize = 12 };
        var change = new Button { Content = L.T("변경…"), VerticalAlignment = VerticalAlignment.Center };
        change.Click += async (_, _) => await StudioDialogAsync();
        Grid.SetColumn(_lbStudioSummary, 1); Grid.SetColumn(change, 2);
        studio.Children.Add(_lbStudioSwatch); studio.Children.Add(_lbStudioSummary); studio.Children.Add(change);
        body.Children.Add(studio);
        UpdateStudioSummary();

        return LbCard(L.T("3. 출력 설정"), body, null, _lb.OutputOpen, v => { _lb.OutputOpen = v; SaveLookbookSoon(); });
    }

    static string LightingLabel(LightingMode m) => m switch
    {
        LightingMode.Soft => L.T("부드러운 조명 & 부드러운 그림자"),
        LightingMode.Natural => L.T("자연광 조명 & 자연스러운 그림자"),
        LightingMode.Cinematic => L.T("영화 같은 드라마틱한 조명"),
        _ => L.T("밝고 선명한 하이키 스튜디오 조명"),
    };

    static Windows.UI.Color ParseHex(string hex)
    {
        try
        {
            var h = hex.TrimStart('#');
            return Windows.UI.Color.FromArgb(255, Convert.ToByte(h[..2], 16), Convert.ToByte(h[2..4], 16), Convert.ToByte(h[4..6], 16));
        }
        catch { return Windows.UI.Color.FromArgb(255, 0xDC, 0xDC, 0xDC); }
    }

    void UpdateStudioSummary()
    {
        if (_lbStudioSummary == null || _lbStudioSwatch == null) return;
        var s = _lb.Settings;
        if (s.BackgroundMode == BackgroundMode.Studio)
        {
            _lbStudioSwatch.Background = new SolidColorBrush(ParseHex(s.StudioColor));
            _lbStudioSummary.Text = L.F("스튜디오 단색 · {0}", s.StudioColor.ToUpperInvariant()) + "\n" + L.F("조명: {0}", LightingLabel(s.Lighting));
        }
        else
        {
            _lbStudioSwatch.Background = s.BackgroundImage is { } p && File.Exists(p)
                ? new ImageBrush { ImageSource = LoadBitmap(p, 80), Stretch = Stretch.UniformToFill } : ThemeBrush("CardBackgroundFillColorDefaultBrush");
            _lbStudioSummary.Text = L.F("배경 이미지 · {0}", Path.GetFileName(s.BackgroundImage ?? "-")) + "\n" + L.F("조명: {0}", LightingLabel(s.Lighting));
        }
    }

    async Task StudioDialogAsync()
    {
        var s = _lb.Settings;
        var mode = s.BackgroundMode; var color = s.StudioColor; var light = s.Lighting; var bg = s.BackgroundImage;
        var panel = new StackPanel { Spacing = 12, Width = 520 };
        var studioPart = new StackPanel { Spacing = 6 };
        var locationPart = new StackPanel { Spacing = 6 };
        void Refresh() { studioPart.Visibility = mode == BackgroundMode.Studio ? Visibility.Visible : Visibility.Collapsed; locationPart.Visibility = mode == BackgroundMode.Location ? Visibility.Visible : Visibility.Collapsed; }

        panel.Children.Add(Seg(new[] { L.T("스튜디오 단색"), L.T("배경 이미지") }, mode == BackgroundMode.Studio ? 0 : 1, i => { mode = i == 0 ? BackgroundMode.Studio : BackgroundMode.Location; Refresh(); }));

        var picker = new ColorPicker { Color = ParseHex(color), IsAlphaEnabled = false, IsMoreButtonVisible = false, IsColorSliderVisible = true, IsHexInputVisible = true, ColorSpectrumShape = ColorSpectrumShape.Box };
        picker.ColorChanged += (_, e) => color = $"#{e.NewColor.R:x2}{e.NewColor.G:x2}{e.NewColor.B:x2}";
        studioPart.Children.Add(picker);
        panel.Children.Add(studioPart);

        var thumbs = new GridView { SelectionMode = ListViewSelectionMode.Single, MaxHeight = 260 };
        void LoadThumbs()
        {
            thumbs.Items.Clear();
            foreach (var f in DefaultBackgrounds())
            {
                var item = new GridViewItem { Tag = f, Content = new Image { Source = LoadBitmap(f, 160), Width = 110, Height = 110, Stretch = Stretch.UniformToFill } };
                ToolTipService.SetToolTip(item, Path.GetFileName(f));
                thumbs.Items.Add(item);
                if (string.Equals(f, bg, StringComparison.OrdinalIgnoreCase)) thumbs.SelectedItem = item;
            }
        }
        LoadThumbs();
        thumbs.SelectionChanged += (_, _) => { if (thumbs.SelectedItem is GridViewItem { Tag: string f }) bg = f; };
        var add = new Button { Content = L.T("배경 이미지 추가…") };
        add.Click += async (_, _) =>
        {
            var p = new FileOpenPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(p, WinRT.Interop.WindowNative.GetWindowHandle(this));
            foreach (var ext in ImageUtil.ImageExtensions) p.FileTypeFilter.Add(ext);
            if (await p.PickSingleFileAsync() is { } f)
            {
                var dest = Path.Combine(LbDir, "backgrounds", Path.GetFileName(f.Path));
                File.Copy(f.Path, dest, true);
                bg = dest;
                LoadThumbs();
            }
        };
        locationPart.Children.Add(new TextBlock { Text = L.T("배경 프리셋 (클릭해서 선택)"), Style = Res("SubText") });
        locationPart.Children.Add(thumbs);
        locationPart.Children.Add(add);
        panel.Children.Add(locationPart);

        var lights = new[] { LightingMode.Soft, LightingMode.Hard, LightingMode.Natural, LightingMode.Cinematic };
        var lc = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch, Header = L.T("조명") };
        foreach (var l in lights) lc.Items.Add(LightingLabel(l));
        lc.SelectedIndex = Array.IndexOf(lights, light);
        lc.SelectionChanged += (_, _) => { if (lc.SelectedIndex >= 0) light = lights[lc.SelectedIndex]; };
        panel.Children.Add(lc);
        Refresh();

        var dlg = new ContentDialog
        {
            Title = L.T("스튜디오 환경"), Content = new ScrollViewer { Content = panel, MaxHeight = 620 },
            PrimaryButtonText = L.T("적용"), CloseButtonText = L.T("취소"), DefaultButton = ContentDialogButton.Primary, XamlRoot = Content.XamlRoot,
        };
        if (await dlg.ShowAsync() != ContentDialogResult.Primary) return;
        s.BackgroundMode = mode; s.StudioColor = color; s.Lighting = light; s.BackgroundImage = bg;
        SaveLookbookSoon();
        UpdateStudioSummary();
    }

    void UpdateStartButton()
    {
        var n = Math.Min(_lb.Selected.Count, Math.Max(0, 8 - OccupiedCount));
        LbStartText.Text = n > 0 ? L.F("▶ 촬영 시작 ({0}컷)", n) : L.T("▶ 촬영 시작");
        LbStartButton.IsEnabled = n > 0;
    }

    // =====================================================================
    // Sidebar width grip
    // =====================================================================

    void HookSidebarGrip()
    {
        bool drag = false; double startX = 0, startW = 0;
        LbGrip.PointerPressed += (_, e) => { drag = true; startX = e.GetCurrentPoint(null).Position.X; startW = LbSideColumn.ActualWidth; LbGrip.CapturePointer(e.Pointer); };
        LbGrip.PointerMoved += (_, e) => { if (drag) LbSideColumn.Width = new GridLength(Math.Clamp(startW + e.GetCurrentPoint(null).Position.X - startX, 400, 900)); };
        LbGrip.PointerReleased += (_, e) => { if (!drag) return; drag = false; LbGrip.ReleasePointerCapture(e.Pointer); _lb.SidebarWidth = LbSideColumn.ActualWidth; SaveLookbookSoon(); };
    }

    // =====================================================================
    // Generation
    // =====================================================================

    async void LbStart_Click(object sender, RoutedEventArgs e)
    {
        var targets = LookbookCatalog.DisplayOrder.Where(_lb.Selected.Contains).Take(Math.Max(0, 8 - OccupiedCount)).ToList();
        if (targets.Count == 0 || _lbService == null) return;
        _lb.Selected.Clear();
        var isMulti = targets.Count > 1;
        var seed = _lb.Seed;
        var snapshot = _lb.Settings.Clone();
        var inputs = new Dictionary<InputSlot, string>(_lb.Inputs);
        var pend = targets.Select(a => new Pending { Angle = a }).ToList();
        _lbPending.AddRange(pend);
        BuildLookbookSidebar();
        RenderLookbookResults();

        var chunks = pend.Chunk(Math.Max(1, _lb.BatchSize)).ToList();
        for (int ci = 0; ci < chunks.Count; ci++)
        {
            await Task.WhenAll(chunks[ci].Select(p => RunShotAsync(p, inputs, snapshot, isMulti, seed)));
            if (ci < chunks.Count - 1) await Task.Delay(1500);
        }
    }

    async Task RunShotAsync(Pending p, Dictionary<InputSlot, string> allInputs, LookbookSettings snapshot, bool isMulti, long seed)
    {
        if (p.Cts.IsCancellationRequested) { _lbPending.Remove(p); RenderLookbookResults(); return; }
        p.Failure = null;
        p.Retry = () => RunShotAsync(p, allInputs, snapshot, false, seed);
        var filtered = LookbookCatalog.FilterInputs(allInputs, p.Angle);
        var result = new LookbookResult { Id = p.Id, Angle = p.Angle, Seed = seed, Snapshot = snapshot.Clone(), Inputs = filtered };
        try
        {
            var body = await Task.Run(() => LookbookService.BuildShotRequest(filtered, p.Angle, snapshot, isMulti, seed));
            result.ImagePath = await _lbService!.RunAsync(body, p.Angle, seed, result, _s.OutputDirectory, p.Cts.Token);
            _lb.Results.Add(result);
            SaveLookbookSoon();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { p.Failure = ReportShotFailure(p.Angle, ex, snapshot.Model, snapshot); }
        finally
        {
            if (p.Failure == null || p.Cts.IsCancellationRequested) _lbPending.Remove(p);
            RenderLookbookResults();
            UpdateStartButton();
        }
    }

    /// <summary>The lookbook page has no visible banner, so failures are shown on the card itself.</summary>
    FailureReport.Report ReportShotFailure(ShotAngle angle, Exception ex, string model, LookbookSettings s)
        => FailureReport.Build(ex, model, $"{s.AspectRatio} · {s.Resolution}", _proxy.RecentLog);

    async Task ShowFailureDetailAsync(ShotAngle angle, FailureReport.Report rep)
    {
        var dlg = new ContentDialog
        {
            Title = L.F("[{0}] 생성 실패", AngleLabel(angle)), XamlRoot = Content.XamlRoot, CloseButtonText = L.T("닫기"), PrimaryButtonText = L.T("오류 정보 복사"),
            Content = new ScrollViewer { MaxHeight = 480, Content = new TextBlock { Text = rep.Reason + Environment.NewLine + Environment.NewLine + rep.Detail, IsTextSelectionEnabled = true, TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Consolas"), FontSize = 12 } },
        };
        if (await dlg.ShowAsync() == ContentDialogResult.Primary) SetClipboardText(rep.Reason + Environment.NewLine + Environment.NewLine + rep.Detail);
    }

    /// <summary>Red box with the failure reason and a Details button.</summary>
    FrameworkElement FailureBox(ShotAngle angle, FailureReport.Report rep, params Button[] extra)
    {
        var red = Windows.UI.Color.FromArgb(255, 0xE5, 0x48, 0x4D);
        var sp = new StackPanel { Spacing = 8, Padding = new Thickness(12), VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new FontIcon { Glyph = "", FontSize = 22, Foreground = new SolidColorBrush(red), HorizontalAlignment = HorizontalAlignment.Center });
        sp.Children.Add(new TextBlock { Text = L.T("생성 실패"), FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(red), HorizontalAlignment = HorizontalAlignment.Center });
        sp.Children.Add(new TextBlock { Text = rep.Reason, TextWrapping = TextWrapping.Wrap, FontSize = 12, TextAlignment = TextAlignment.Center, MaxLines = 6, TextTrimming = TextTrimming.CharacterEllipsis });
        var btns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, HorizontalAlignment = HorizontalAlignment.Center };
        btns.Children.Add(MiniButton(L.T("자세히"), async () => await ShowFailureDetailAsync(angle, rep)));
        foreach (var b in extra) btns.Children.Add(b);
        sp.Children.Add(btns);
        return sp;
    }

    async Task RegenerateAsync(LookbookResult r)
    {
        if (_lbBusy.Contains(r.Id) || _lbService == null) return;
        var seed = _lbCardSeeds.TryGetValue(r.Id, out var cs) ? cs : Random.Shared.Next(1, 1_000_000);
        _lbBusy.Add(r.Id); _lbCardErrors.Remove(r.Id); r.Confirmed = false; RenderLookbookResults();
        try
        {
            var tmp = new LookbookResult { Id = r.Id, Angle = r.Angle, Seed = seed, Snapshot = r.Snapshot, Inputs = r.Inputs };
            var body = await Task.Run(() => LookbookService.BuildShotRequest(r.Inputs, r.Angle, r.Snapshot, false, seed));
            r.ImagePath = await _lbService.RunAsync(body, r.Angle, seed, tmp, _s.OutputDirectory, CancellationToken.None);
            r.Seed = seed;
            _lbCardSeeds[r.Id] = seed;
            SaveLookbookSoon();
        }
        catch (Exception ex) { _lbCardErrors[r.Id] = ReportShotFailure(r.Angle, ex, r.Snapshot.Model, r.Snapshot); }
        finally { _lbBusy.Remove(r.Id); RenderLookbookResults(); }
    }

    async Task EditAsync(LookbookResult r)
    {
        if (_lbBusy.Contains(r.Id) || _lbService == null) return;
        if (!_lbEditPrompts.TryGetValue(r.Id, out var text) || string.IsNullOrWhiteSpace(text))
        {
            ShowBanner(L.T("수정 내용을 입력하세요"), L.T("카드 아래 입력칸에 바꿀 내용을 적은 뒤 '수정'을 누르세요."), InfoBarSeverity.Informational);
            return;
        }
        _lbBusy.Add(r.Id); _lbCardErrors.Remove(r.Id); r.Confirmed = false; RenderLookbookResults();
        try
        {
            var body = await Task.Run(() => LookbookService.BuildEditRequest(r.ImagePath, text, r.Snapshot, r.Seed));
            r.ImagePath = await _lbService.RunAsync(body, r.Angle, r.Seed, r, _s.OutputDirectory, CancellationToken.None);
            _lbEditPrompts[r.Id] = "";
            SaveLookbookSoon();
        }
        catch (Exception ex) { _lbCardErrors[r.Id] = ReportShotFailure(r.Angle, ex, r.Snapshot.Model, r.Snapshot); }
        finally { _lbBusy.Remove(r.Id); RenderLookbookResults(); }
    }

    // =====================================================================
    // Results grid
    // =====================================================================

    void RenderLookbookResults()
    {
        LbResults.Children.Clear();
        var items = _lb.Results.Select(r => (Angle: r.Angle, Result: (LookbookResult?)r, Pending: (Pending?)null))
            .Concat(_lbPending.Select(p => (Angle: p.Angle, Result: (LookbookResult?)null, Pending: (Pending?)p)))
            .OrderBy(x => Array.IndexOf(LookbookCatalog.DisplayOrder, x.Angle)).Take(8).ToList();
        for (int i = 0; i < 8; i++)
        {
            FrameworkElement cell = i < items.Count
                ? (items[i].Result is { } r ? ResultCard(r) : PendingCard(items[i].Pending!))
                : new Microsoft.UI.Xaml.Shapes.Rectangle
                {
                    RadiusX = 12, RadiusY = 12, StrokeThickness = 1.5, StrokeDashArray = new DoubleCollection { 4, 3 },
                    Stroke = new SolidColorBrush(Windows.UI.Color.FromArgb(110, 160, 160, 170)),
                };
            Grid.SetRow(cell, i / 4); Grid.SetColumn(cell, i % 4);
            LbResults.Children.Add(cell);
        }
    }

    Border CardShell(UIElement header, UIElement image, UIElement? footer, bool confirmed)
    {
        var g = new Grid();
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition());
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var head = new Border { Child = header, Padding = new Thickness(9, 5, 7, 5), Background = ThemeBrush("PaneBrush"), BorderThickness = new Thickness(0, 0, 0, 1), BorderBrush = ThemeBrush("CardStrokeColorDefaultBrush") };
        g.Children.Add(head);
        Grid.SetRow((FrameworkElement)image, 1);
        g.Children.Add(image);
        if (footer != null)
        {
            var f = new Border { Child = footer, Padding = new Thickness(7), BorderThickness = new Thickness(0, 1, 0, 0), BorderBrush = ThemeBrush("CardStrokeColorDefaultBrush") };
            Grid.SetRow(f, 2);
            g.Children.Add(f);
        }
        return new Border
        {
            Child = g, CornerRadius = new CornerRadius(12), Background = ThemeBrush("CardBackgroundFillColorDefaultBrush"),
            BorderThickness = new Thickness(confirmed ? 2 : 1),
            BorderBrush = confirmed ? new SolidColorBrush(Green) : ThemeBrush("CardStrokeColorDefaultBrush"),
        };
    }

    static Button MiniButton(string text, Action click, string? tip = null)
    {
        var b = new Button { Content = text, FontSize = 10.5, Padding = new Thickness(6, 1, 6, 2), MinWidth = 0, MinHeight = 0 };
        if (tip != null) ToolTipService.SetToolTip(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    FrameworkElement PendingCard(Pending p)
    {
        var head = new Grid();
        head.Children.Add(new TextBlock { Text = AngleLabel(p.Angle), FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
        var cancel = MiniButton(p.Failure != null ? "✕" : L.T("✕ 취소"), () => { p.Cts.Cancel(); _lbPending.Remove(p); RenderLookbookResults(); UpdateStartButton(); }, p.Failure != null ? L.T("닫기") : null);
        cancel.HorizontalAlignment = HorizontalAlignment.Right;
        head.Children.Add(cancel);
        if (p.Failure is { } fail)
        {
            var retry = MiniButton(L.T("다시 시도"), async () => { if (p.Retry is { } run) { p.Failure = null; RenderLookbookResults(); await run(); } });
            return CardShell(head, new Grid { Children = { FailureBox(p.Angle, fail, retry) } }, null, false);
        }
        var center = new StackPanel { Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        center.Children.Add(new ProgressRing { IsActive = true, Width = 34, Height = 34 });
        center.Children.Add(new TextBlock { Text = L.T("생성 중…"), HorizontalAlignment = HorizontalAlignment.Center, Style = Res("SubText") });
        return CardShell(head, new Grid { Children = { center } }, null, false);
    }

    FrameworkElement ResultCard(LookbookResult r)
    {
        var busy = _lbBusy.Contains(r.Id);
        var head = new Grid();
        var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        title.Children.Add(new TextBlock { Text = AngleLabel(r.Angle), FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, FontSize = 12 });
        title.Children.Add(new TextBlock { Text = $"SEED {r.Seed}", FontFamily = new FontFamily("Consolas"), FontSize = 11, Style = Res("SubText"), VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(title);
        var acts = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Right };
        if (!busy && !r.Confirmed) acts.Children.Add(MiniButton(L.T("확인"), () => { r.Confirmed = true; SaveLookbookSoon(); RenderLookbookResults(); }, L.T("확인 완료로 표시")));
        if (!busy) acts.Children.Add(MiniButton("JSON", async () => await SaveConfigJsonAsync(r), L.T("설정값(JSON) 저장")));
        if (!busy) acts.Children.Add(MiniButton("✕", () => { _lb.Results.Remove(r); SaveLookbookSoon(); RenderLookbookResults(); UpdateStartButton(); }, L.T("삭제")));
        head.Children.Add(acts);

        var img = new Grid { Background = ThemeBrush("SolidBackgroundFillColorBaseBrush") };
        var image = new Image { Source = LoadBitmap(r.ImagePath, 900), Stretch = Stretch.Uniform, Opacity = busy ? 0.35 : 1 };
        image.Tapped += (_, _) => { if (!busy) OpenPreview(LookbookImageRefs(), LookbookImageRefs().First(i => i.Id == r.Id)); };
        img.Children.Add(image);
        if (r.Confirmed)
            img.Children.Add(new Border
            {
                Background = new SolidColorBrush(Green), CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 2, 6, 2), Margin = new Thickness(8),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                Child = new TextBlock { Text = L.T("확인 완료"), FontSize = 10, Foreground = new SolidColorBrush(Colors.Black), FontWeight = Microsoft.UI.Text.FontWeights.Bold },
            });
        if (busy)
        {
            var c = new StackPanel { Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            c.Children.Add(new ProgressRing { IsActive = true, Width = 30, Height = 30 });
            c.Children.Add(new TextBlock { Text = L.T("수정·재생성 중…"), Style = Res("SubText"), HorizontalAlignment = HorizontalAlignment.Center });
            img.Children.Add(c);
        }
        else if (_lbCardErrors.TryGetValue(r.Id, out var err))
        {
            image.Opacity = 0.25;
            var close = MiniButton(L.T("닫기"), () => { _lbCardErrors.Remove(r.Id); RenderLookbookResults(); });
            img.Children.Add(FailureBox(r.Angle, err, close));
        }

        var foot = new StackPanel { Spacing = 6, IsHitTestVisible = !busy, Opacity = busy ? 0.5 : 1 };
        var r1 = new Grid { ColumnSpacing = 5 };
        r1.ColumnDefinitions.Add(new ColumnDefinition());
        r1.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        r1.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var edit = new TextBox { PlaceholderText = L.T("수정 내용 입력"), FontSize = 12, Text = _lbEditPrompts.GetValueOrDefault(r.Id, "") };
        edit.TextChanged += (_, _) => _lbEditPrompts[r.Id] = edit.Text;
        edit.KeyDown += async (_, e) => { if (e.Key == Windows.System.VirtualKey.Enter) await EditAsync(r); };
        var editBtn = new Button { Content = L.T("수정"), Style = (Style)Application.Current.Resources["AccentButtonStyle"], FontSize = 12 };
        editBtn.Click += async (_, _) => await EditAsync(r);
        var regen = new Button { Content = L.T("재생성"), FontSize = 12 };
        ToolTipService.SetToolTip(regen, L.T("아래 시드로 같은 설정을 다시 생성 (🎲로 새 시드)"));
        regen.Click += async (_, _) => await RegenerateAsync(r);
        Grid.SetColumn(editBtn, 1); Grid.SetColumn(regen, 2);
        r1.Children.Add(edit); r1.Children.Add(editBtn); r1.Children.Add(regen);
        foot.Children.Add(r1);

        var r2 = new Grid { ColumnSpacing = 5 };
        r2.ColumnDefinitions.Add(new ColumnDefinition());
        r2.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        r2.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var seedBox = new NumberBox { Value = _lbCardSeeds.GetValueOrDefault(r.Id, r.Seed), Minimum = 0, Maximum = int.MaxValue, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Hidden, FontSize = 12 };
        seedBox.ValueChanged += (_, e) => { if (!double.IsNaN(e.NewValue)) _lbCardSeeds[r.Id] = (long)e.NewValue; };
        var dice = new Button { Content = "🎲", FontSize = 12 };
        dice.Click += (_, _) => seedBox.Value = Random.Shared.Next(1, 1_000_000);
        var save = new Button { Content = L.T("⬇ 저장"), FontSize = 12 };
        save.Click += async (_, _) => await SaveLookbookImageAsAsync(r);
        Grid.SetColumn(dice, 1); Grid.SetColumn(save, 2);
        r2.Children.Add(seedBox); r2.Children.Add(dice); r2.Children.Add(save);
        foot.Children.Add(r2);

        return CardShell(head, img, foot, r.Confirmed);
    }

    List<ImageRef> LookbookImageRefs() => _lb.Results
        .OrderBy(x => Array.IndexOf(LookbookCatalog.DisplayOrder, x.Angle))
        .Select(x => new ImageRef { Id = x.Id, Path = x.ImagePath, Mime = x.ImagePath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ? "image/jpeg" : "image/png" })
        .ToList();

    async Task SaveLookbookImageAsAsync(LookbookResult r)
    {
        var picker = new FileSavePicker { SuggestedFileName = Path.GetFileNameWithoutExtension(r.ImagePath) };
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
        var ext = Path.GetExtension(r.ImagePath);
        picker.FileTypeChoices.Add(ext.TrimStart('.').ToUpperInvariant(), new List<string> { ext });
        if (await picker.PickSaveFileAsync() is { } f) File.Copy(r.ImagePath, f.Path, true);
    }

    async Task SaveConfigJsonAsync(LookbookResult r)
    {
        var picker = new FileSavePicker { SuggestedFileName = $"config_{LookbookCatalog.AngleKo(r.Angle)}_seed{r.Seed}" };
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
        picker.FileTypeChoices.Add("JSON", new List<string> { ".json" });
        if (await picker.PickSaveFileAsync() is { } f) await File.WriteAllTextAsync(f.Path, LookbookState.ExportConfig(r));
    }

    async void LbImportConfig_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
        picker.FileTypeFilter.Add(".json");
        picker.FileTypeFilter.Add(".png");
        if (await picker.PickSingleFileAsync() is not { } f) return;
        try
        {
            var json = f.Path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                ? await File.ReadAllTextAsync(f.Path)
                : PngMetadata.Extract(await File.ReadAllBytesAsync(f.Path));
            if (json == null) { ShowBanner(L.T("설정을 찾을 수 없습니다"), L.T("JSON 파일이나 이 앱(또는 AI 룩북 스튜디오)이 만든 PNG만 불러올 수 있습니다."), InfoBarSeverity.Warning); return; }
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            _lb.ApplyConfig(doc.RootElement);
            SaveLookbookSoon();
            BuildLookbookSidebar();
            ShowBanner(L.T("설정을 불러왔습니다"), Path.GetFileName(f.Path), InfoBarSeverity.Success);
        }
        catch (Exception ex) { ShowBanner(L.T("설정을 불러오지 못했습니다"), ex.Message, InfoBarSeverity.Error); }
    }

    async void LbReset_Click(object sender, RoutedEventArgs e)
    {
        if (!await Confirm(L.T("룩북 초기화"), L.T("에셋, 결과, 설정을 모두 처음 상태로 되돌립니다. 저장된 결과 이미지 파일은 지워지지 않습니다."), L.T("초기화"))) return;
        foreach (var p in _lbPending) p.Cts.Cancel();
        _lbPending.Clear();
        var keepWidth = _lb.SidebarWidth;
        _lb = new LookbookState { SidebarWidth = keepWidth };
        _lb.Settings.BackgroundImage = DefaultBackgrounds().FirstOrDefault();
        _lbEditPrompts.Clear(); _lbCardSeeds.Clear();
        SaveLookbook();
        BuildLookbookSidebar();
        RenderLookbookResults();
    }
}
