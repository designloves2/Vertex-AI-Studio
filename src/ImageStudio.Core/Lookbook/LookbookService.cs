using System.Text.Json.Nodes;

namespace ImageStudio.Core.Lookbook;

/// <summary>
/// Port of AI LOOKBOOK STUDIO's generateShot / editShot. The prompt design is unchanged; the call goes through
/// the app's proxy (OpenAI-style chat request + `vertex` options) instead of the Gemini API key server.
/// </summary>
public sealed class LookbookService
{
    readonly Func<ProxyClient> _client;

    /// <summary>Downscale (longest side) + re-encode for upload; set by the app (WinRT imaging). Returns (bytes, mime).</summary>
    public static Func<byte[], int, (byte[] Bytes, string Mime)>? Resize { get; set; }

    public LookbookService(Func<ProxyClient> client) => _client = client;

    static string DataUri(string path, int maxDim)
    {
        var bytes = File.ReadAllBytes(path);
        var mime = ImageInfo.SniffMime(bytes);
        if (Resize != null)
        {
            var (b, m) = Resize(bytes, maxDim);
            bytes = b; mime = m;
        }
        return $"data:{mime};base64,{Convert.ToBase64String(bytes)}";
    }

    static JsonObject ImagePart(string uri) => new() { ["type"] = "image_url", ["image_url"] = new JsonObject { ["url"] = uri } };
    static JsonObject TextPart(string t) => new() { ["type"] = "text", ["text"] = t };

    static JsonObject Vertex(LookbookSettings s, long seed, bool legacy)
    {
        var imageConfig = new JsonObject { ["aspectRatio"] = s.AspectRatio };
        if (!legacy) imageConfig["imageSize"] = s.Resolution;
        var vertex = new JsonObject
        {
            ["generationConfig"] = new JsonObject
            {
                ["responseModalities"] = new JsonArray("TEXT", "IMAGE"),
                ["imageConfig"] = imageConfig,
                ["seed"] = seed,
            },
        };
        if (s.UseSearch && !legacy)
        {
            var types = new JsonObject { ["webSearch"] = new JsonObject() };
            if (s.Model.Contains("3.1-flash", StringComparison.OrdinalIgnoreCase)) types["imageSearch"] = new JsonObject();
            vertex["tools"] = new JsonArray(new JsonObject { ["googleSearch"] = new JsonObject { ["searchTypes"] = types } });
        }
        return vertex;
    }

    /// <summary>Builds the chat request for one shot (exactly the original prompt layout).</summary>
    public static JsonObject BuildShotRequest(IReadOnlyDictionary<InputSlot, string> inputs, ShotAngle angle, LookbookSettings s,
        bool isMultiShot, long seed)
    {
        var parts = new JsonArray();
        var isBack = LookbookCatalog.IsBack(angle);
        var hasOuterBack = inputs.ContainsKey(InputSlot.OUTER_BACK);

        foreach (var (slot, label) in LookbookCatalog.Slots)
        {
            if (!inputs.TryGetValue(slot, out var path) || !File.Exists(path)) continue;
            if (slot == InputSlot.POSE && isMultiShot) continue;
            // Ghosting prevention: an outer back hides the inner top on back views.
            if (isBack && hasOuterBack && slot is InputSlot.TOP_FRONT or InputSlot.TOP_BACK) continue;
            var name = slot.ToString();
            var maxDim = slot == InputSlot.FACE || name.Contains("FRONT") || name.Contains("BACK") ? 3072 : 2048;
            parts.Add(TextPart($"[INPUT IMAGE: {label}]"));
            parts.Add(ImagePart(DataUri(path, maxDim)));
        }

        var bgInstruction = LookbookTexts.BackgroundStudio.Replace("{COLOR}", string.IsNullOrWhiteSpace(s.StudioColor) ? "#dcdcdc" : s.StudioColor);
        if (s.BackgroundMode == BackgroundMode.Location && s.BackgroundImage is { } bg && File.Exists(bg))
        {
            parts.Add(ImagePart(DataUri(bg, 3072)));
            bgInstruction = LookbookTexts.BackgroundLocation;
        }

        var hasPose = inputs.ContainsKey(InputSlot.POSE) && !isMultiShot;
        var pose = hasPose ? LookbookTexts.PoseWithImage : LookbookTexts.PoseDefault;
        var shoes = inputs.ContainsKey(InputSlot.SHOES) ? LookbookTexts.FootwearProvided : LookbookTexts.FootwearMissing;
        var framing = angle is ShotAngle.CLOSEUP_45_FRONT or ShotAngle.CLOSEUP_45_BACK ? LookbookTexts.FramingUpperCloseup : "";

        var prompt = $"""

            [SHOOT INSTRUCTION] {LookbookCatalog.Template(angle)}
            {framing}
            [LIGHTING] 그림자는 항상 1시 방향(우측 상단)으로 드리워지도록 고정하며, 조명은 이에 맞춰 반대 방향에서 비춥니다. 구체적으로 "{LookbookCatalog.LightingPrompt(s.Lighting)}" 방식을 적용합니다.
            {pose}
            {shoes}
            [USER REQUEST] "{s.AdditionalPrompt}"
            [BACKGROUND] {bgInstruction}

            """;
        parts.Add(TextPart(prompt));

        var legacy = LookbookCatalog.IsLegacyModel(s.Model);
        var messages = new JsonArray();
        if (!legacy)
            messages.Add(new JsonObject
            {
                ["role"] = "system",
                ["content"] = LookbookTexts.SystemInstructionTemplate.Replace("{MODEL_SPECS}", LookbookTexts.ModelSpecs),
            });
        messages.Add(new JsonObject { ["role"] = "user", ["content"] = parts });

        return new JsonObject
        {
            ["model"] = s.Model,
            ["aspect_ratio"] = s.AspectRatio,
            ["n"] = 1,
            ["messages"] = messages,
            ["vertex"] = Vertex(s, seed, legacy),
        };
    }

    /// <summary>editShot: the current result image + an edit instruction.</summary>
    public static JsonObject BuildEditRequest(string imagePath, string editPrompt, LookbookSettings s, long seed)
    {
        var model = LookbookCatalog.IsLegacyModel(s.Model) ? "gemini-3-pro-image" : s.Model;
        var parts = new JsonArray
        {
            ImagePart(DataUri(imagePath, 3072)),
            TextPart($"[EDIT] Modify this image: \"{editPrompt}\". Keep identity and garment design. The output must strictly maintain the aspect ratio: {s.AspectRatio}."),
        };
        var es = s.Clone();
        es.Model = model;
        es.UseSearch = false;
        return new JsonObject
        {
            ["model"] = model,
            ["aspect_ratio"] = s.AspectRatio,
            ["n"] = 1,
            ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = parts }),
            ["vertex"] = Vertex(es, seed, false),
        };
    }

    /// <summary>Runs a request and saves the image (PNG gets the settings embedded) under outputDir\Lookbook\yyyyMMdd.</summary>
    public async Task<string> RunAsync(JsonObject body, ShotAngle angle, long seed, LookbookResult forMeta, string outputDir, CancellationToken ct)
    {
        var res = await _client().ChatAsync(body, stream: false, ct: ct);
        var (images, text) = ImageInfo.Extract(res.Content);
        if (images.Count == 0)
            throw new ProxyException(string.IsNullOrWhiteSpace(text) ? "Model returned no image." : text, 400);
        var img = images[0];
        var bytes = Convert.FromBase64String(img.Base64);
        if (PngMetadata.IsPng(bytes)) bytes = PngMetadata.Inject(bytes, LookbookState.ExportConfig(forMeta));

        var dir = Path.Combine(outputDir, "Lookbook", DateTime.Now.ToString("yyyyMMdd"));
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, $"lookbook_{LookbookCatalog.AngleKo(angle).Replace(' ', '_')}_seed{seed}_{DateTime.Now:HHmmss_fff}{Store.MimeExt(ImageInfo.SniffMime(bytes))}");
        await File.WriteAllBytesAsync(file, bytes, ct);
        return file;
    }
}
