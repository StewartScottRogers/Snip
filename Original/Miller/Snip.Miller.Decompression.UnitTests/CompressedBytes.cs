using System.IO.Compression;
using System.Text;
using Snip.Decompression;

namespace Snip.Miller.Decompression;

/// <summary>Makes compressed data for the tests, and reads it as far as it goes.</summary>
internal static class CompressedBytes
{
    public static byte[] Gzip(string text) => Gzip(Encoding.UTF8.GetBytes(text));

    public static byte[] Gzip(byte[] bytes, CompressionLevel level = CompressionLevel.Optimal)
    {
        byte[] trailer = [.. BitConverter.GetBytes(Crc32.Append(0, bytes)), .. BitConverter.GetBytes(bytes.Length)];
        return [.. GzipHeader(0), .. Deflate(bytes, level), .. trailer];
    }

    /// <summary>The ten bytes a gzip member starts with.</summary>
    public static byte[] GzipHeader(byte fields) => [0x1F, 0x8B, 8, fields, 0, 0, 0, 0, 0, 3];

    public static byte[] Zlib(string text)
    {
        using MemoryStream compressed = new();
        using (ZLibStream zlib = new(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            zlib.Write(Encoding.UTF8.GetBytes(text));
        }

        return compressed.ToArray();
    }

    public static byte[] Deflate(byte[] bytes, CompressionLevel level)
    {
        if (bytes.Length == 0)
        {
            // An empty block; DeflateStream writes nothing at all.
            return [3, 0];
        }

        using MemoryStream compressed = new();
        using (DeflateStream deflate = new(compressed, level, leaveOpen: true))
        {
            deflate.Write(bytes);
        }

        return compressed.ToArray();
    }

    /// <summary>Reads everything, and gives the bytes before the error with its message, which is <c>end</c> when there was none and <c>cut short</c> for data that ends too early.</summary>
    public static (byte[] Bytes, string End) ReadAll(Func<CompressedInput, IEnumerable<ReadOnlyMemory<byte>>> decode, byte[] compressed)
    {
        using MemoryStream bytes = new();
        try
        {
            foreach (ReadOnlyMemory<byte> segment in decode(new CompressedInput(new MemoryStream(compressed))))
            {
                bytes.Write(segment.Span);
            }

            return (bytes.ToArray(), "end");
        }
        catch (CompressedDataException exception) when (exception.Error == CompressedDataError.Truncated)
        {
            return (bytes.ToArray(), "cut short");
        }
        catch (IOException exception)
        {
            return (bytes.ToArray(), exception.Message);
        }
    }

    public static (string Text, string End) ReadText(Func<CompressedInput, IEnumerable<ReadOnlyMemory<byte>>> decode, byte[] compressed)
    {
        (byte[] bytes, string end) = ReadAll(decode, compressed);
        return (Encoding.UTF8.GetString(bytes), end);
    }
}
