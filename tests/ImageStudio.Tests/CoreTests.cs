using ImageStudio.Core.Lookbook;
using System.Text.Json.Nodes;
using ImageStudio.Core;

namespace ImageStudio.Tests;

public class HistoryBuilderTests
{
    static readonly HistoryBuilder Hb = new(img => "B64" + img.Id);
    static int _seq;

    static Message U(string text, params ImageRef[] imgs) => new() { Seq = ++_seq, Role = Roles.User, Text = text, Images = imgs.ToList() };
    static Message A(string text, string status = MessageStatus.Ok, params ImageRef[] imgs) =>
        new() { Seq = ++_seq, Role = Roles.Assistant, Text = text, Status = status, Images = imgs.ToList() };
    static ImageRef Img(string id, string kind = ImageKind.Generated) => new() { Id = id, Mime = "image/png", Kind = kind };

    [Fact]
    public void InlinesOnlyNewestImages_OlderBecomeText()
    {
        var all = new List<Message>
        {
            U("one"), A("", MessageStatus.Ok, Img("i1")),
            U("two"), A("", MessageStatus.Ok, Img("i2")),
            U("three"), A("", MessageStatus.Ok, Img("i3")),
            U("four"),
        };
        var r = Hb.Build(all, maxImages: 2);
        Assert.Equal(2, r.InlinedImages);
        Assert.Equal(1, r.TextImages);
        var first = (string)r.Messages[1]!["content"]!;
        Assert.Contains("[이전 이미지: one]", first);
        Assert.Contains("data:image/png;base64,B64i3", (string)r.Messages[5]!["content"]!);
        Assert.Equal("four", (string)r.Messages[6]!["content"]!);
    }

    [Fact]
    public void PinnedImageAlwaysIncluded()
    {
        var all = new List<Message>
        {
            U("one"), A("", MessageStatus.Ok, Img("i1")),
            U("two"), A("", MessageStatus.Ok, Img("i2")),
            U("three"),
        };
        var r = Hb.Build(all, maxImages: 1, pinnedImageId: "i1");
        Assert.Equal(2, r.InlinedImages);
    }

    [Fact]
    public void FailedTurnsAreSkipped()
    {
        var all = new List<Message> { U("bad"), A("", MessageStatus.Error), U("good"), A("ok", MessageStatus.Ok, Img("x")), U("next") };
        var r = Hb.Build(all, 3);
        Assert.Equal(3, r.Messages.Count);
        Assert.Equal("good", (string)r.Messages[0]!["content"]!);
    }

    [Fact]
    public void SummaryReplacesEarlierTurns()
    {
        var all = new List<Message>
        {
            U("old"), A("", MessageStatus.Ok, Img("o1")),
            new() { Seq = ++_seq, Role = Roles.Summary, Text = "요약", Images = { Img("o1", ImageKind.Kept) } },
            U("after"),
        };
        var r = Hb.Build(all, 3, systemPrompt: "sys");
        Assert.Equal("system", (string)r.Messages[0]!["role"]!);
        Assert.Contains("요약", (string)r.Messages[1]!["content"]!);
        Assert.Contains("B64o1", (string)r.Messages[2]!["content"]!);
        Assert.Equal("after", (string)r.Messages[3]!["content"]!);
        Assert.Equal(4, r.Messages.Count);
    }

    [Fact]
    public void EnhancedPromptIsSent_AttachmentsAsImageUrl()
    {
        var u = U("raw", Img("att", ImageKind.Attached));
        u.Enhanced = "enhanced";
        var r = Hb.Build(new List<Message> { u }, 3);
        var parts = r.Messages[0]!["content"]!.AsArray();
        Assert.Equal("enhanced", (string)parts[0]!["text"]!);
        Assert.Equal("image_url", (string)parts[1]!["type"]!);
    }

    [Fact]
    public void OutputIsDeterministic()
    {
        var all = new List<Message> { U("a"), A("t", MessageStatus.Ok, Img("1")), U("b") };
        Assert.Equal(Hb.Build(all, 3).Messages.ToJsonString(), Hb.Build(all, 3).Messages.ToJsonString());
    }
}

public class ImageRequestTests
{
    [Fact]
    public void MapsSettingsToVertexFields()
    {
        var s = new GenerationSettings { AspectRatio = "auto", Size = ImageSize.K4, Format = OutputFormat.Jpeg, Person = PersonGeneration.DontAllow, GoogleSearch = true };
        var body = ImageRequest.Build(s, new JsonArray());
        Assert.Equal("2:3", (string)body["aspect_ratio"]!);
        var gc = body["vertex"]!["generationConfig"]!;
        Assert.Equal("4K", (string)gc["imageConfig"]!["imageSize"]!);
        Assert.Equal("image/jpeg", (string)gc["imageConfig"]!["imageOutputOptions"]!["mimeType"]!);
        Assert.Equal("ALLOW_NONE", (string)gc["imageConfig"]!["personGeneration"]!);
        Assert.Equal("MEDIUM", (string)gc["thinkingConfig"]!["thinkingLevel"]!);
        Assert.NotNull(body["vertex"]!["tools"]![0]!["googleSearch"]);
    }

    [Fact]
    public void ExtractsMarkdownImages()
    {
        var (imgs, text) = ImageInfo.Extract("설명\n\n![image 1](data:image/png;base64,AAAA)");
        Assert.Single(imgs);
        Assert.Equal("image/png", imgs[0].Mime);
        Assert.Equal("설명", text);
    }
}

public class StoreTests
{
    [Fact]
    public void RoundTripsConversationMessagesImages()
    {
        var dir = Path.Combine(Path.GetTempPath(), "vas-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var store = new Store(new AppPaths(dir));
            var c = new Conversation { Title = "t" };
            store.SaveConversation(c);
            var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");
            var img = store.SaveImageBytes(c.Id, png, "image/png", ImageKind.Generated);
            Assert.Equal((1, 1), (img.Width, img.Height));
            store.SaveMessage(new Message { ConversationId = c.Id, Seq = 1, Role = Roles.User, Text = "hi" });
            store.SaveMessage(new Message { ConversationId = c.Id, Seq = 2, Role = Roles.Assistant, Images = { img } });
            var msgs = store.LoadMessages(c.Id);
            Assert.Equal(2, msgs.Count);
            Assert.Single(msgs[1].Images);
            Assert.Equal(1, store.ListConversations("hi")[0].MessageCount);
            store.TrashConversation(c.Id);
            Assert.Empty(store.ListConversations());
            store.PurgeTrash(all: true);
            Assert.Equal(0, store.TrashCount());
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); try { Directory.Delete(dir, true); } catch { } }
    }
}

public class GoogleSetupTests
{
    [Fact]
    public void ReadsExistingProxyEnv()
    {
        var f = Path.Combine(Path.GetTempPath(), "vas-env-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(f, "﻿# c\nGOOGLE_CLOUD_PROJECT_ID=my-proj\nGOOGLE_CLOUD_LOCATION=us-central1\nPORT=3000\n");
        try
        {
            var s = GoogleSetup.ReadEnv(f)!;
            Assert.Equal("my-proj", s.ProjectId);
            Assert.Equal("us-central1", s.Location);
            Assert.Null(s.Model);
        }
        finally { File.Delete(f); }
    }

    [Fact]
    public void EmbeddedProxyUrlUsesPort3001ByDefault()
    {
        var s = new AppSettings();
        Assert.Equal("http://127.0.0.1:3001", s.EffectiveProxyUrl);
        s.UseEmbeddedProxy = false;
        Assert.Equal("http://127.0.0.1:3000", s.EffectiveProxyUrl);
    }
}

public class ModelCatalogTests
{
    [Theory]
    [InlineData("gemini-3.1-flash-lite-image", "Nano Banana 2 lite (gemini-3.1-flash-lite-image)")]
    [InlineData("gemini-nano-banana-2.1", "Nano Banana 2.1 (gemini-nano-banana-2.1)")]
    [InlineData("gemini-3-pro-image", "Nano Banana Pro (gemini-3-pro-image)")]
    [InlineData("imagen-4.0-generate-001", "imagen-4.0-generate-001")]
    public void LabelShowsFriendlyNameAndId(string id, string expected) => Assert.Equal(expected, ModelCatalog.Label(id));
}

[Collection("Localization")]
public class LocalizationTests
{
    static string SrcDir()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "src", "ImageStudio.App"))) d = d.Parent;
        return Path.Combine(d!.FullName, "src");
    }

    [Fact]
    public void EveryKoreanUiStringHasAnEnglishTranslation()
    {
        var rx = new System.Text.RegularExpressions.Regex(@"L\.[TF]\(""((?:[^""\\]|\\.)*)""");
        var missing = new List<string>();
        foreach (var f in Directory.GetFiles(SrcDir(), "*.cs", SearchOption.AllDirectories))
        {
            if (f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") || f.EndsWith("L.En.cs")) continue;
            foreach (System.Text.RegularExpressions.Match m in rx.Matches(File.ReadAllText(f)))
            {
                var key = System.Text.RegularExpressions.Regex.Unescape(m.Groups[1].Value);
                if (!L.English.ContainsKey(key)) missing.Add($"{Path.GetFileName(f)}: {key}");
            }
        }
        Assert.Empty(missing);
    }

    [Fact]
    public void EnglishModeTranslatesAndKoreanModeKeepsSource()
    {
        L.Init("en");
        Assert.Equal("New conversation", L.T("새 대화"));
        Assert.Equal("Downloading 42%", L.F("다운로드 {0}%", 42));
        L.Init("ko");
        Assert.Equal("새 대화", L.T("새 대화"));
        L.Init("system");
    }
}

[Collection("Localization")]
public class FailureReportTests
{
    static FailureReport.Report R(Exception e) { L.Init("ko"); return FailureReport.Build(e, "m", "1:1 · 1K · png", new[] { "[IMAGES] Gemini image HTTP 400" }); }

    [Fact]
    public void SafetyBlockIsNamed() =>
        Assert.StartsWith("안전 정책으로 차단", R(new ProxyException("Image blocked by IMAGE_SAFETY", 400)).Reason);

    [Fact]
    public void ModelRefusalTextIsShown() =>
        Assert.Contains("그 요청은 도와드릴 수 없습니다", R(new ProxyException("그 요청은 도와드릴 수 없습니다", 400)).Reason);

    [Fact]
    public void ProxyDownAndQuotaAreExplained()
    {
        Assert.Contains("내장 프록시", R(new ProxyException("refused", 0, proxyDown: true)).Reason);
        Assert.Contains("429", R(new ProxyException("Resource exhausted", 429)).Reason);
    }

    [Fact]
    public void DetailCarriesStatusRawBodyAndProxyLog()
    {
        var d = R(new ProxyException("bad", 400) { RawBody = "{\"error\":{\"message\":\"bad\",\"code\":400}}" }).Detail;
        Assert.Contains("HTTP 400", d);
        Assert.Contains("\"code\":400", d);
        Assert.Contains("[IMAGES] Gemini image HTTP 400", d);
    }
}

public class LookbookTests
{
    static string Png()
    {
        var f = Path.Combine(Path.GetTempPath(), "lb-" + Guid.NewGuid().ToString("N") + ".png");
        File.WriteAllBytes(f, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg=="));
        return f;
    }

    static List<string> Labels(System.Text.Json.Nodes.JsonObject body) =>
        body["messages"]!.AsArray().Last()!["content"]!.AsArray()
            .Select(p => (string?)p!["text"]).Where(t => t != null && t.StartsWith("[INPUT IMAGE:")).Select(t => t!).ToList();

    [Fact]
    public void FrontShotUsesFrontGarmentsAndKeepsPromptLayout()
    {
        var img = Png();
        var inputs = new Dictionary<InputSlot, string> { [InputSlot.FACE] = img, [InputSlot.TOP_FRONT] = img, [InputSlot.TOP_BACK] = img, [InputSlot.POSE] = img };
        var filtered = LookbookCatalog.FilterInputs(inputs, ShotAngle.FRONT);
        Assert.False(filtered.ContainsKey(InputSlot.TOP_BACK));
        var body = LookbookService.BuildShotRequest(filtered, ShotAngle.FRONT, new LookbookSettings(), isMultiShot: true, seed: 7);
        Assert.Equal(new[] { "[INPUT IMAGE: 1. 모델 얼굴]", "[INPUT IMAGE: 5. 상의 (정면)]" }, Labels(body));   // pose ignored in multi-shot
        var msgs = body["messages"]!.AsArray();
        Assert.Equal("system", (string)msgs[0]!["role"]!);
        Assert.Contains("PROFESSIONAL LEISURE SPORTS LOOKBOOK", (string)msgs[0]!["content"]!);
        Assert.Contains("MASTER IDENTITY", (string)msgs[0]!["content"]!);
        Assert.Equal(7, (long)body["vertex"]!["generationConfig"]!["seed"]!);
        var prompt = (string)msgs[1]!["content"]!.AsArray().Last()!["text"]!;
        Assert.Contains("[SHOOT INSTRUCTION]", prompt);
        Assert.Contains("#dcdcdc", prompt);
        Assert.Contains("맨발", prompt);   // no shoes → barefoot rule
    }

    [Fact]
    public void BackShotWithOuterBackHidesInnerTop()
    {
        var img = Png();
        var inputs = new Dictionary<InputSlot, string> { [InputSlot.FACE] = img, [InputSlot.OUTER_BACK] = img, [InputSlot.TOP_BACK] = img };
        var body = LookbookService.BuildShotRequest(LookbookCatalog.FilterInputs(inputs, ShotAngle.BACK), ShotAngle.BACK, new LookbookSettings(), false, 1);
        Assert.Equal(new[] { "[INPUT IMAGE: 1. 모델 얼굴]", "[INPUT IMAGE: 4. 아웃터 (뒷면)]" }, Labels(body));
    }

    [Fact]
    public void LegacyModelHasNoSystemInstructionOrImageSize()
    {
        var body = LookbookService.BuildShotRequest(new Dictionary<InputSlot, string>(), ShotAngle.FRONT, new LookbookSettings { Model = "gemini-2.5-flash-image" }, false, 1);
        Assert.Single(body["messages"]!.AsArray());
        Assert.Null(body["vertex"]!["generationConfig"]!["imageConfig"]!["imageSize"]);
    }

    [Fact]
    public void PngMetadataRoundTripsAndFileNamesMapToSlots()
    {
        var png = File.ReadAllBytes(Png());
        var json = "{\"prompt\":\"한글 테스트\",\"seed\":42}";
        Assert.Equal(json, PngMetadata.Extract(PngMetadata.Inject(png, json)));
        Assert.Equal(InputSlot.FACE, LookbookCatalog.SlotFromFileName(@"C:\x\1.jpg"));
        Assert.Equal(InputSlot.ACCESSORY_3, LookbookCatalog.SlotFromFileName("12.png"));
        Assert.Null(LookbookCatalog.SlotFromFileName("13.png"));
    }

    [Fact]
    public void HighlightFollowsSelectedAngles()
    {
        var both = new[] { ShotAngle.FRONT, ShotAngle.BACK };
        Assert.Equal(LookbookCatalog.Highlight.Both, LookbookCatalog.SlotHighlight(InputSlot.FACE, both));
        Assert.Equal(LookbookCatalog.Highlight.Back, LookbookCatalog.SlotHighlight(InputSlot.TOP_BACK, both));
        Assert.Equal(LookbookCatalog.Highlight.None, LookbookCatalog.SlotHighlight(InputSlot.TOP_BACK, new[] { ShotAngle.FRONT }));
    }
}
