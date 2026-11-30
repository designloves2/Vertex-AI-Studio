using System.Text.Json;
using System.Text.Json.Serialization;

namespace ImageStudio.Core.Lookbook;

/// <summary>The 12 asset slots of AI LOOKBOOK STUDIO (same ids and order).</summary>
public enum InputSlot
{
    FACE, POSE, OUTER_FRONT, OUTER_BACK, TOP_FRONT, TOP_BACK, BOTTOM_FRONT, BOTTOM_BACK,
    SHOES, ACCESSORY, ACCESSORY_2, ACCESSORY_3,
}

/// <summary>The 8 shot angles, declared in the fixed result display order.</summary>
public enum ShotAngle
{
    FRONT, BACK, LEFT_45, RIGHT_45, CLOSEUP_45_FRONT, CLOSEUP_45_BACK, CLOSEUP_BOTTOM_FRONT, CLOSEUP_BOTTOM_BACK,
}

public enum BackgroundMode { Studio, Location }
public enum LightingMode { Soft, Hard, Natural, Cinematic }

public static class LookbookCatalog
{
    /// <summary>Slot labels exactly as the prompts reference them (Korean, kept in every UI language).</summary>
    public static readonly (InputSlot Slot, string PromptLabel)[] Slots =
    {
        (InputSlot.FACE, "1. 모델 얼굴"), (InputSlot.POSE, "2. 모델 포즈"),
        (InputSlot.OUTER_FRONT, "3. 아웃터 (정면)"), (InputSlot.OUTER_BACK, "4. 아웃터 (뒷면)"),
        (InputSlot.TOP_FRONT, "5. 상의 (정면)"), (InputSlot.TOP_BACK, "6. 상의 (뒷면)"),
        (InputSlot.BOTTOM_FRONT, "7. 하의 (정면)"), (InputSlot.BOTTOM_BACK, "8. 하의 (뒷면)"),
        (InputSlot.SHOES, "9. 신발"), (InputSlot.ACCESSORY, "10. 악세서리 1"),
        (InputSlot.ACCESSORY_2, "11. 악세서리 2"), (InputSlot.ACCESSORY_3, "12. 악세서리 3"),
    };

    public static string PromptLabel(InputSlot s) => Slots.First(x => x.Slot == s).PromptLabel;

    /// <summary>Korean angle names (original ShotAngle enum values; used in file names and prompts).</summary>
    public static string AngleKo(ShotAngle a) => a switch
    {
        ShotAngle.FRONT => "정면", ShotAngle.BACK => "뒷면", ShotAngle.LEFT_45 => "좌측 45도", ShotAngle.RIGHT_45 => "우측 45도",
        ShotAngle.CLOSEUP_45_FRONT => "상반신 정면", ShotAngle.CLOSEUP_45_BACK => "상반신 뒷면",
        ShotAngle.CLOSEUP_BOTTOM_FRONT => "하반신 정면", _ => "하반신 뒷면",
    };

    public static readonly ShotAngle[] FullBody = { ShotAngle.FRONT, ShotAngle.LEFT_45, ShotAngle.RIGHT_45, ShotAngle.BACK };
    public static readonly ShotAngle[] CloseUps = { ShotAngle.CLOSEUP_45_FRONT, ShotAngle.CLOSEUP_45_BACK, ShotAngle.CLOSEUP_BOTTOM_FRONT, ShotAngle.CLOSEUP_BOTTOM_BACK };
    public static readonly ShotAngle[] DisplayOrder = (ShotAngle[])Enum.GetValues(typeof(ShotAngle));

    public static bool IsBack(ShotAngle a) => a is ShotAngle.BACK or ShotAngle.CLOSEUP_45_BACK or ShotAngle.CLOSEUP_BOTTOM_BACK;

    static readonly InputSlot[] Common = { InputSlot.FACE, InputSlot.POSE, InputSlot.SHOES, InputSlot.ACCESSORY, InputSlot.ACCESSORY_2, InputSlot.ACCESSORY_3 };
    static readonly InputSlot[] FrontOnly = { InputSlot.OUTER_FRONT, InputSlot.TOP_FRONT, InputSlot.BOTTOM_FRONT };
    static readonly InputSlot[] BackOnly = { InputSlot.OUTER_BACK, InputSlot.TOP_BACK, InputSlot.BOTTOM_BACK };

    /// <summary>filterInputsByAngle: common slots + front or back garment slots.</summary>
    public static Dictionary<InputSlot, string> FilterInputs(IReadOnlyDictionary<InputSlot, string> inputs, ShotAngle angle)
    {
        var keep = Common.Concat(IsBack(angle) ? BackOnly : FrontOnly).ToHashSet();
        return inputs.Where(kv => keep.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    public enum Highlight { None, Front, Back, Both }

    /// <summary>getSlotHighlightClass: which slots the selected angles will use.</summary>
    public static Highlight SlotHighlight(InputSlot slot, IReadOnlyCollection<ShotAngle> selected)
    {
        if (selected.Count == 0) return Highlight.None;
        bool front = selected.Any(a => !IsBack(a)), back = selected.Any(IsBack);
        if (Common.Contains(slot)) return front && back ? Highlight.Both : front ? Highlight.Front : back ? Highlight.Back : Highlight.None;
        if (FrontOnly.Contains(slot) && front) return Highlight.Front;
        if (BackOnly.Contains(slot) && back) return Highlight.Back;
        return Highlight.None;
    }

    /// <summary>Bulk upload: files named 1.jpg … 12.png go to the matching slot.</summary>
    public static InputSlot? SlotFromFileName(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path).Split('.')[0].Trim();
        return int.TryParse(name, out var n) && n >= 1 && n <= 12 ? Slots[n - 1].Slot : null;
    }

    public static string LightingPrompt(LightingMode m) => m switch
    {
        LightingMode.Soft => LookbookTexts.Lighting_soft,
        LightingMode.Natural => LookbookTexts.Lighting_natural,
        LightingMode.Cinematic => LookbookTexts.Lighting_cinematic,
        _ => LookbookTexts.Lighting_hard,
    };

    public static string Template(ShotAngle a) => a switch
    {
        ShotAngle.FRONT => LookbookTexts.Template_FRONT,
        ShotAngle.BACK => LookbookTexts.Template_BACK,
        ShotAngle.LEFT_45 => LookbookTexts.Template_LEFT_45,
        ShotAngle.RIGHT_45 => LookbookTexts.Template_RIGHT_45,
        ShotAngle.CLOSEUP_45_FRONT => LookbookTexts.Template_CLOSEUP_45_FRONT,
        ShotAngle.CLOSEUP_45_BACK => LookbookTexts.Template_CLOSEUP_45_BACK,
        ShotAngle.CLOSEUP_BOTTOM_FRONT => LookbookTexts.Template_CLOSEUP_BOTTOM_FRONT,
        _ => LookbookTexts.Template_CLOSEUP_BOTTOM_BACK,
    };

    /// <summary>2.5 Flash gets neither the system instruction nor an image size (as in the original).</summary>
    public static bool IsLegacyModel(string model) => model.Contains("2.5-flash", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Everything that shapes a shot (snapshot stored with each result for regenerate / JSON export).</summary>
public sealed class LookbookSettings
{
    public string Model { get; set; } = "gemini-3-pro-image";
    public string AspectRatio { get; set; } = "2:3";
    public string Resolution { get; set; } = "2K";
    public BackgroundMode BackgroundMode { get; set; } = BackgroundMode.Studio;
    public string StudioColor { get; set; } = "#dcdcdc";
    public LightingMode Lighting { get; set; } = LightingMode.Hard;
    /// <summary>Location background image (file path).</summary>
    public string? BackgroundImage { get; set; }
    public string AdditionalPrompt { get; set; } = "";
    public bool UseSearch { get; set; }

    public LookbookSettings Clone() => (LookbookSettings)MemberwiseClone();
}

public sealed class LookbookResult
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public ShotAngle Angle { get; set; }
    public string ImagePath { get; set; } = "";
    public long Seed { get; set; }
    public bool Confirmed { get; set; }
    public LookbookSettings Snapshot { get; set; } = new();
    /// <summary>Asset files used for this shot (already filtered by angle).</summary>
    public Dictionary<InputSlot, string> Inputs { get; set; } = new();
}

/// <summary>Persistent lookbook workspace (lookbook.json in the shared data folder).</summary>
public sealed class LookbookState
{
    public LookbookSettings Settings { get; set; } = new();
    public Dictionary<InputSlot, string> Inputs { get; set; } = new();
    public List<ShotAngle> Selected { get; set; } = new();
    public List<LookbookResult> Results { get; set; } = new();
    public int BatchSize { get; set; } = 1;
    public long Seed { get; set; } = Random.Shared.Next(1, 1_000_000);
    public string Memo { get; set; } = LookbookTexts.SavedMemo;
    public double SidebarWidth { get; set; } = 480;
    public double AdditionalPromptHeight { get; set; } = 108;
    public double MemoHeight { get; set; } = 108;
    public bool AssetsOpen { get; set; } = true;
    public bool OutputOpen { get; set; } = true;

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    public static LookbookState Load(string path)
    {
        try { if (File.Exists(path)) return JsonSerializer.Deserialize<LookbookState>(File.ReadAllText(path), Json) ?? new(); }
        catch { }
        return new();
    }

    public void Save(string path)
    {
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
        File.Move(tmp, path, true);
    }

    /// <summary>The JSON exported per result (same keys as the original "config_*.json").</summary>
    public static string ExportConfig(LookbookResult r) => JsonSerializer.Serialize(new Dictionary<string, object?>
    {
        ["prompt"] = r.Snapshot.AdditionalPrompt,
        ["seed"] = r.Seed,
        ["model"] = r.Snapshot.Model,
        ["aspectRatio"] = r.Snapshot.AspectRatio,
        ["resolution"] = r.Snapshot.Resolution,
        ["bgMode"] = r.Snapshot.BackgroundMode == BackgroundMode.Studio ? "studio" : "location",
        ["lightingMode"] = r.Snapshot.Lighting.ToString().ToLowerInvariant(),
        ["studioColor"] = r.Snapshot.StudioColor,
        ["angle"] = LookbookCatalog.AngleKo(r.Angle),
    }, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    /// <summary>Applies an imported config (JSON file or PNG metadata) like the original handleImportConfig.</summary>
    public void ApplyConfig(JsonElement c)
    {
        string? S(string k) => c.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        Settings.AdditionalPrompt = S("prompt") ?? "";
        Seed = c.TryGetProperty("seed", out var sd) && sd.TryGetInt64(out var seed) ? seed : Random.Shared.Next(1, 1_000_000);
        if (S("model") is { Length: > 0 } m) Settings.Model = m.Replace("-preview", "");
        Settings.AspectRatio = S("aspectRatio") ?? "2:3";
        Settings.Resolution = S("resolution") ?? "2K";
        Settings.BackgroundMode = S("bgMode") == "studio" ? BackgroundMode.Studio : BackgroundMode.Location;
        Settings.Lighting = Enum.TryParse<LightingMode>(S("lightingMode"), true, out var lm) ? lm : LightingMode.Soft;
        Settings.StudioColor = S("studioColor") ?? "#dcdcdc";
    }
}
