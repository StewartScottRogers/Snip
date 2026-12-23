using Snip.Decompression;

namespace Snip.Gdu.Tui.Actions.Viewing.Compressed;

/// <summary>Decompresses a bzip2 file as Go's <c>compress/bzip2</c> does: its streams one after another, and anything else after a stream refused.</summary>
internal static class Bzip2Text
{
    private const int HeaderLength = 4;

    /// <summary>The text of every stream.</summary>
    /// <param name="file">The file.</param>
    /// <returns>Segments, each valid until the next is asked for.</returns>
    public static IEnumerable<ReadOnlyMemory<byte>> Decompress(Stream file)
    {
        CompressedInput input = new(file);
        Bzip2Decoder decoder = new();
        while (!input.IsAtEnd)
        {
            ThrowUnlessHeader(input.Peek(HeaderLength));
            foreach (ReadOnlyMemory<byte> segment in decoder.DecodeStream(input).WithViewedFailures("bzip2 data invalid"))
            {
                yield return segment;
            }
        }
    }

    // The first stream is known to start with BZh. A header cut off is left to the decoder.
    private static void ThrowUnlessHeader(ReadOnlySpan<byte> header)
    {
        ReadOnlySpan<byte> magic = "BZh"u8;
        int length = Math.Min(header.Length, magic.Length);
        int same = header.CommonPrefixLength(magic);
        if (same < length)
        {
            throw Invalid(same < 2 ? "bad magic value in continuation file" : "non-Huffman entropy encoding");
        }

        if (header.Length == HeaderLength && !Bzip2Decoder.StartsWithMagic(header))
        {
            throw Invalid("invalid compression level");
        }
    }

    private static ViewedFileException Invalid(string reason) => new($"bzip2 data invalid: {reason}");
}
