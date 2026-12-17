using System.IO.Compression;

namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// Inflates the zlib streams Git stores objects and pack entries in.
/// </summary>
internal static class ZLibInflater
{
    /// <summary>Inflates the zlib stream that starts at an offset; bytes after the stream's end are ignored.</summary>
    public static byte[] Inflate(byte[] bytes, int offset)
    {
        using MemoryStream compressed = new(bytes, offset, bytes.Length - offset, writable: false);
        using ZLibStream inflater = new(compressed, CompressionMode.Decompress);
        using MemoryStream inflated = new();
        inflater.CopyTo(inflated);
        return inflated.ToArray();
    }
}
