using Snip.Csvkit.Agate.Csv;
using Snip.Decompression;

namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>
/// Decompresses a whole file as CPython 3.14.11's <c>DecompressReader</c> reads one for <c>bz2.open</c> and
/// <c>lzma.open</c> (<c>Lib/compression/_common/_streams.py</c>): its streams one after another, ignoring data after
/// the first stream that is not a stream. A <c>.gz</c> file has rules of its own, in <see cref="GzipFileDecoder"/>.
/// </summary>
internal static class CompressedFile
{
    /// <summary>The most bytes a file may decompress to: as many as .NET allows characters in the string it is decoded to.</summary>
    internal const int MaximumDecompressedLength = 0x3FFFFFDF;

    /// <summary><c>io.DEFAULT_BUFFER_SIZE</c>, how much compressed data Python reads at a time (<c>Modules/_io/_iomodule.h</c>).</summary>
    internal const int PythonReadSize = 128 * 1024;

    /// <summary>How much decompressed data a <c>TextIOWrapper</c> asks for at a time (<c>Modules/_io/textio.c</c> line 1281).</summary>
    internal const int PythonChunkSize = 8192;

    /// <summary>The most bytes any format needs to tell that a stream starts: the six of xz.</summary>
    private const int LongestMagic = 6;

    /// <summary>Decompresses a <c>.gz</c> file.</summary>
    /// <param name="bytes">The file.</param>
    internal static byte[] DecompressGzip(byte[] bytes) => GzipFileDecoder.Decompress(bytes, MaximumDecompressedLength);

    /// <summary>Decompresses a <c>.bz2</c> file.</summary>
    /// <param name="bytes">The file.</param>
    internal static byte[] DecompressBzip2(byte[] bytes) => Decompress(bytes, new Bzip2StreamDecoder(), MaximumDecompressedLength);

    /// <summary>Decompresses a <c>.xz</c> file, which may also be in the older <c>.lzma</c> format (<c>lzma.FORMAT_AUTO</c>).</summary>
    /// <param name="bytes">The file.</param>
    internal static byte[] DecompressXz(byte[] bytes) => Decompress(bytes, new LzmaAutoStreamDecoder(), MaximumDecompressedLength);

    /// <summary>Decompresses every stream of a file.</summary>
    /// <param name="bytes">The file.</param>
    /// <param name="decoder">Decodes one stream.</param>
    /// <param name="maximumLength">The most bytes the file may decompress to.</param>
    /// <exception cref="PythonException">The data is bad, truncated or too long.</exception>
    internal static byte[] Decompress(byte[] bytes, ICompressedStreamDecoder decoder, int maximumLength)
    {
        CompressedInput input = new(new MemoryStream(bytes));
        DecompressedOutput output = new(maximumLength);
        decoder.DecodeStream(input, output);
        bool isStream = true;
        while (isStream && !input.IsAtEnd)
        {
            isStream = DecodeStreamUnlessTrailingData(input, decoder, output);
        }

        return output.ToArray();
    }

    private static bool DecodeStreamUnlessTrailingData(CompressedInput input, ICompressedStreamDecoder decoder, DecompressedOutput output)
    {
        int outputStart = output.Length;
        bool startsWithMagic = decoder.StartsWithMagic(input.Peek(LongestMagic));
        long firstReadEnd = ((input.Position / PythonReadSize) + 1) * PythonReadSize;
        try
        {
            decoder.DecodeStream(input, output);
            return true;
        }
        catch (PythonException error) when (error.TypeName == decoder.DataErrorTypeName && !startsWithMagic
            && IsInFirstDecompressCall(input.Position, firstReadEnd, output.Length - outputStart))
        {
            output.Truncate(outputStart);
            return false;
        }
    }

    /// <summary>Python ignores only an error its first <c>decompress</c> call of a stream raises: one met in the block already read, before a chunk of output is full.</summary>
    private static bool IsInFirstDecompressCall(long position, long firstReadEnd, int produced) => position <= firstReadEnd && produced < PythonChunkSize;
}
