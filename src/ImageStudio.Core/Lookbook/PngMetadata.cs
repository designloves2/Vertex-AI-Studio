using System.Buffers.Binary;
using System.Text;

namespace ImageStudio.Core.Lookbook;

/// <summary>
/// Settings embedded in result PNGs, compatible with AI LOOKBOOK STUDIO (iTXt chunk, keyword "GeminiStudioConfig").
/// </summary>
public static class PngMetadata
{
    public const string Keyword = "GeminiStudioConfig";
    static readonly byte[] Signature = { 137, 80, 78, 71, 13, 10, 26, 10 };

    public static bool IsPng(byte[] b) => b.Length > 8 && b.AsSpan(0, 8).SequenceEqual(Signature);

    /// <summary>Inserts an uncompressed iTXt chunk with the JSON text before IEND.</summary>
    public static byte[] Inject(byte[] png, string json)
    {
        if (!IsPng(png)) return png;
        var kw = Encoding.Latin1.GetBytes(Keyword);
        var text = Encoding.UTF8.GetBytes(json);
        var data = new byte[kw.Length + 5 + text.Length];
        kw.CopyTo(data, 0);              // keyword \0, flag 0, method 0, lang "" \0, translated "" \0
        text.CopyTo(data, kw.Length + 5);
        var chunk = new byte[12 + data.Length];
        BinaryPrimitives.WriteUInt32BigEndian(chunk, (uint)data.Length);
        Encoding.ASCII.GetBytes("iTXt").CopyTo(chunk, 4);
        data.CopyTo(chunk, 8);
        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(8 + data.Length), Crc32(chunk.AsSpan(4, 4 + data.Length)));

        var iend = FindChunk(png, "IEND");
        if (iend < 0) return png;
        var result = new byte[png.Length + chunk.Length];
        png.AsSpan(0, iend).CopyTo(result);
        chunk.CopyTo(result, iend);
        png.AsSpan(iend).CopyTo(result.AsSpan(iend + chunk.Length));
        return result;
    }

    /// <summary>Returns the embedded JSON (iTXt or tEXt with our keyword), or null.</summary>
    public static string? Extract(byte[] png)
    {
        if (!IsPng(png)) return null;
        int pos = 8;
        while (pos + 12 <= png.Length)
        {
            var len = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(pos));
            var type = Encoding.ASCII.GetString(png, pos + 4, 4);
            if (pos + 12 + len > png.Length) break;
            var data = png.AsSpan(pos + 8, len);
            if (type is "iTXt" or "tEXt")
            {
                var z = data.IndexOf((byte)0);
                if (z > 0 && Encoding.Latin1.GetString(data[..z]) == Keyword)
                {
                    if (type == "tEXt") return Encoding.Latin1.GetString(data[(z + 1)..]);
                    // iTXt: flag, method, lang\0, translated\0, text
                    var rest = data[(z + 3)..];
                    var l1 = rest.IndexOf((byte)0); rest = rest[(l1 + 1)..];
                    var l2 = rest.IndexOf((byte)0); rest = rest[(l2 + 1)..];
                    return Encoding.UTF8.GetString(rest);
                }
            }
            if (type == "IEND") break;
            pos += 12 + len;
        }
        return null;
    }

    static int FindChunk(byte[] png, string type)
    {
        int pos = 8;
        while (pos + 12 <= png.Length)
        {
            var len = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(pos));
            if (Encoding.ASCII.GetString(png, pos + 4, 4) == type) return pos;
            pos += 12 + len;
        }
        return -1;
    }

    static readonly uint[] Table = Enumerable.Range(0, 256).Select(n =>
    {
        uint c = (uint)n;
        for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
        return c;
    }).ToArray();

    static uint Crc32(ReadOnlySpan<byte> bytes)
    {
        uint c = 0xFFFFFFFFu;
        foreach (var b in bytes) c = Table[(c ^ b) & 0xFF] ^ (c >> 8);
        return c ^ 0xFFFFFFFFu;
    }
}
