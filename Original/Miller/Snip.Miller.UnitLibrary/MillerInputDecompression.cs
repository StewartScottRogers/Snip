using Snip.Decompression;
using Snip.Miller.Decompression;
using Snip.Miller.Options;

namespace Snip.Miller;

/// <summary>
/// Decompresses gzip, zlib, bzip2 and Zstandard input a segment at a time, making of the streams in it what the Go packages of mlr 6.24.0
/// make: every gzip or bzip2 stream and every zstd frame is read, and the first zlib stream alone. Damaged data gives the text before it,
/// then an <see cref="IOException"/> with Go's message. The data is hostile: what is held stays bounded, and nothing calls itself once per stream.
/// </summary>
internal static class MillerInputDecompression
{
    /// <summary>The most bytes one segment holds: what <see cref="Bzip2Decoder"/> and <see cref="ZstdDecoder"/> give at once.</summary>
    public const int LargestSegment = 64 * 1024;

    private static readonly Dictionary<MillerFileInputEncoding, Func<CompressedInput, IEnumerable<ReadOnlyMemory<byte>>>> Decoders = new()
    {
        [MillerFileInputEncoding.Gzip] = GzipDecoder.Decode,
        [MillerFileInputEncoding.Zlib] = ZlibDecoder.Decode,
        [MillerFileInputEncoding.Bzip2] = Bzip2,
        [MillerFileInputEncoding.Zstd] = Zstd,
    };

    /// <summary>The messages of klauspost/compress 1.20.5, as measured with mlr, but for damage inside a block, where it has many.</summary>
    private static readonly Dictionary<CompressedDataError, string> ZstdMessages = new()
    {
        [CompressedDataError.Truncated] = "unexpected EOF",
        [CompressedDataError.UnsupportedFormat] = "invalid input: magic number mismatch",
        [CompressedDataError.UnsupportedOptions] = "reserved bit set on frame header",
        [CompressedDataError.UnknownDictionary] = "unknown dictionary",
        [CompressedDataError.WindowTooLarge] = "window size exceeded",
        [CompressedDataError.ReservedBlockType] = "invalid input: reserved block type encountered",
        [CompressedDataError.WrongChecksum] = "CRC check failed",
        [CompressedDataError.ContentSizeExceeded] = "frame size exceeded",
        [CompressedDataError.ContentSizeNotReached] = "frame size does not match size on stream",
    };

    /// <summary>Decompresses data; its header is read at once for gzip and zlib, as Go's <c>NewReader</c> does.</summary>
    /// <param name="input">The compressed data.</param>
    /// <param name="encoding">Gzip, zlib, bzip2 or zstd.</param>
    /// <returns>The decompressed bytes, each segment valid until the next is asked for. Reading them throws an <see cref="IOException"/> at damaged data.</returns>
    /// <exception cref="IOException">The data does not start as gzip or zlib data does.</exception>
    public static IEnumerable<ReadOnlyMemory<byte>> Decompress(CompressedInput input, MillerFileInputEncoding encoding)
    {
        Func<CompressedInput, IEnumerable<ReadOnlyMemory<byte>>> decode = Decoders[encoding];
        Func<CompressedDataError, string> message = encoding == MillerFileInputEncoding.Zstd ? ZstdMessage : GoMessage;
        return WithGosErrors(() => decode(input), message);
    }

    private static IEnumerable<ReadOnlyMemory<byte>> WithGosErrors(Func<IEnumerable<ReadOnlyMemory<byte>>> open, Func<CompressedDataError, string> message) =>
        ReadAll(WithGosError(open, message).GetEnumerator(), message);

    private static IEnumerable<ReadOnlyMemory<byte>> ReadAll(IEnumerator<ReadOnlyMemory<byte>> segments, Func<CompressedDataError, string> message)
    {
        using (segments)
        {
            while (WithGosError(segments.MoveNext, message))
            {
                yield return segments.Current;
            }
        }
    }

    private static T WithGosError<T>(Func<T> read, Func<CompressedDataError, string> message)
    {
        try
        {
            return read();
        }
        catch (CompressedDataException exception)
        {
            throw new IOException(message(exception.Error), exception);
        }
    }

    /// <summary>For gzip, zlib and bzip2. The decoder does not say which check of Go's bzip2 reader the data would fail.</summary>
    private static string GoMessage(CompressedDataError error) => error == CompressedDataError.Truncated ? "unexpected EOF" : "bzip2 data invalid";

    private static string ZstdMessage(CompressedDataError error) => ZstdMessages.GetValueOrDefault(error, "corrupted input");

    private static IEnumerable<ReadOnlyMemory<byte>> Zstd(CompressedInput input)
    {
        // An empty input holds no frame, which is no error, unlike an empty gzip or zlib input.
        while (!input.IsAtEnd)
        {
            foreach (ReadOnlyMemory<byte> segment in ZstdDecoder.DecodeStream(input))
            {
                yield return segment;
            }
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
