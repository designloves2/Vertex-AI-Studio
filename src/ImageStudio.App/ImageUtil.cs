using System.Runtime.InteropServices.WindowsRuntime;
using ImageStudio.Core;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace ImageStudio.App;

static class ImageUtil
{
    /// <summary>Re-encodes an image to PNG/JPEG (used only for the exported copy, never for history).</summary>
    public static byte[]? Convert(byte[] bytes, OutputFormat fmt)
    {
        try { return Task.Run(() => ReencodeAsync(bytes, fmt == OutputFormat.Jpeg ? BitmapEncoder.JpegEncoderId : BitmapEncoder.PngEncoderId)).GetAwaiter().GetResult(); }
        catch { return null; }
    }

    public static async Task<byte[]> ReencodeAsync(byte[] bytes, Guid encoderId)
    {
        using var input = new InMemoryRandomAccessStream();
        await input.WriteAsync(bytes.AsBuffer());
        input.Seek(0);
        return await ReencodeAsync(input, encoderId);
    }

    public static async Task<byte[]> ReencodeAsync(IRandomAccessStream input, Guid encoderId)
    {
        var decoder = await BitmapDecoder.CreateAsync(input);
        using var sb = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
        using var output = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(encoderId, output);
        encoder.SetSoftwareBitmap(sb);
        if (encoderId == BitmapEncoder.JpegEncoderId) { /* default quality */ }
        await encoder.FlushAsync();
        var result = new byte[output.Size];
        output.Seek(0);
        await output.ReadAsync(result.AsBuffer(), (uint)output.Size, InputStreamOptions.None);
        return result;
    }

    public static async Task<byte[]> ReadAllAsync(IRandomAccessStream s)
    {
        var data = new byte[s.Size];
        s.Seek(0);
        await s.ReadAsync(data.AsBuffer(), (uint)s.Size, InputStreamOptions.None);
        return data;
    }

    /// <summary>
    /// Lookbook upload: keep PNG/JPEG within maxDim as they are, otherwise scale the longest side down to maxDim
    /// and encode as JPEG (quality 0.95), like the original resizeImage().
    /// </summary>
    public static (byte[] Bytes, string Mime) ResizeForUpload(byte[] bytes, int maxDim)
    {
        try { return Task.Run(() => ResizeAsync(bytes, maxDim)).GetAwaiter().GetResult(); }
        catch { return (bytes, ImageInfo.SniffMime(bytes)); }
    }

    static async Task<(byte[], string)> ResizeAsync(byte[] bytes, int maxDim)
    {
        using var input = new InMemoryRandomAccessStream();
        await input.WriteAsync(bytes.AsBuffer());
        input.Seek(0);
        var decoder = await BitmapDecoder.CreateAsync(input);
        uint w = decoder.PixelWidth, h = decoder.PixelHeight;
        var mime = ImageInfo.SniffMime(bytes);
        if (w <= maxDim && h <= maxDim && mime is "image/png" or "image/jpeg") return (bytes, mime);
        double scale = Math.Min(1.0, (double)maxDim / Math.Max(w, h));
        using var output = new InMemoryRandomAccessStream();
        var props = new BitmapPropertySet { { "ImageQuality", new BitmapTypedValue(0.95, Windows.Foundation.PropertyType.Single) } };
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, output, props);
        using var sb = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore);
        encoder.SetSoftwareBitmap(sb);
        encoder.BitmapTransform.ScaledWidth = (uint)Math.Max(1, Math.Round(w * scale));
        encoder.BitmapTransform.ScaledHeight = (uint)Math.Max(1, Math.Round(h * scale));
        encoder.BitmapTransform.InterpolationMode = BitmapInterpolationMode.Fant;
        await encoder.FlushAsync();
        var result = new byte[output.Size];
        output.Seek(0);
        await output.ReadAsync(result.AsBuffer(), (uint)output.Size, InputStreamOptions.None);
        return (result, "image/jpeg");
    }

    public static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp" };

    /// <summary>Normalises an attachment: PNG/JPEG/WebP are kept as-is, anything else becomes PNG.</summary>
    public static async Task<(byte[] Bytes, string Mime)> NormalizeAsync(byte[] bytes)
    {
        var mime = ImageInfo.SniffMime(bytes);
        bool known = bytes.Length > 4 && ((bytes[0] == 0x89 && bytes[1] == 0x50) || (bytes[0] == 0xFF && bytes[1] == 0xD8) || mime == "image/webp");
        if (known) return (bytes, mime);
        return (await ReencodeAsync(bytes, BitmapEncoder.PngEncoderId), "image/png");
    }
}
