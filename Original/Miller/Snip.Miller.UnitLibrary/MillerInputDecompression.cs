using Snip.Decompression;
using Snip.Miller.Decompression;
using Snip.Miller.Options;

namespace Snip.Miller;

/// <summary>
/// Decompresses gzip, zlib and bzip2 input a segment at a time, making of the streams in it what Go's <c>compress</c> packages make for
/// mlr 6.24.0: every gzip or bzip2 stream is read, and the first zlib stream alone. Damaged data gives the text before it, then an
/// <see cref="IOException"/> with Go's message. The data is hostile: what is held stays bounded, and nothing calls itself once per stream.
/// </summary>
internal static class MillerInputDecompression
{
    /// <summary>The most bytes one segment holds: what <see cref="Bzip2Decoder"/> gives at once.</summary>
    public const int LargestSegment = 64 * 1024;

    /// <summary>Decompresses data; its header is read at once for gzip and zlib, as Go's <c>NewReader</c> does.</summary>
    /// <param name="input">The compressed data.</param>
    /// <param name="encoding">Gzip, zlib or bzip2.</param>
    /// <returns>The decompressed bytes, each segment valid until the next is asked for. Reading them throws an <see cref="IOException"/> at damaged data.</returns>
    /// <exception cref="IOException">The data does not start as gzip or zlib data does.</exception>
    public static IEnumerable<ReadOnlyMemory<byte>> Decompress(CompressedInput input, MillerFileInputEncoding encoding) => WithGosErrors(() => encoding switch
    {
        MillerFileInputEncoding.Gzip => GzipDecoder.Decode(input),
        MillerFileInputEncoding.Zlib => ZlibDecoder.Decode(input),
        _ => Bzip2(input),
    });

    private static IEnumerable<ReadOnlyMemory<byte>> WithGosErrors(Func<IEnumerable<ReadOnlyMemory<byte>>> open) => ReadAll(WithGosError(open).GetEnumerator());

    private static IEnumerable<ReadOnlyMemory<byte>> ReadAll(IEnumerator<ReadOnlyMemory<byte>> segments)
    {
        using (segments)
        {
            while (WithGosError(segments.MoveNext))
            {
                yield return segments.Current;
            }
        }
    }

    private static T WithGosError<T>(Func<T> read)
    {
        try
        {
            return read();
        }
        catch (CompressedDataException exception)
        {
            // The decoder does not say which check of Go's bzip2 reader the data would fail.
            throw new IOException(exception.Error == CompressedDataError.Truncated ? "unexpected EOF" : "bzip2 data invalid", exception);
        }
    }

    private static IEnumerable<ReadOnlyMemory<byte>> Bzip2(CompressedInput input)
    {
        Bzip2Decoder decoder = new();
        string wrongMagic = "bad magic value";
        do
        {
            string? wrongStart = WrongBzip2Start(input.Peek(4), wrongMagic);
            if (wrongStart is not null)
            {
                throw new IOException(wrongStart);
            }

            foreach (ReadOnlyMemory<byte> segment in decoder.DecodeStream(input))
            {
                yield return segment;
            }

            wrongMagic = "bad magic value in continuation file";
        }
        while (!input.IsAtEnd);
    }

    private static string? WrongBzip2Start(ReadOnlySpan<byte> start, string wrongMagic)
    {
        // Go reads the two letters of the magic value together.
        int asExpected = start.CommonPrefixLength("BZh"u8);
        if (start.Length < 2 || asExpected == start.Length)
        {
            return "unexpected EOF";
        }

        return asExpected switch
        {
            < 2 => "bzip2 data invalid: " + wrongMagic,
            2 => "bzip2 data invalid: non-Huffman entropy encoding",
            _ => Bzip2Decoder.StartsWithMagic(start) ? null : "bzip2 data invalid: invalid compression level",
        };
    }
}
