using Snip.Csvkit.Agate.Csv;
using Snip.Decompression;

namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>
/// The exceptions CPython 3.14.11's <c>bz2</c> and <c>lzma</c> modules raise while reading a file
/// (<c>catch_bz2_error</c> in <c>Modules/_bz2module.c</c>, <c>catch_lzma_error</c> in <c>Modules/_lzmamodule.c</c> and
/// <c>DecompressReader.read</c> in <c>Lib/compression/_common/_streams.py</c>), of which <c>gzip</c> shares the one for a truncated file, and snip's own two limits.
/// </summary>
internal static class CompressedDataErrors
{
    /// <summary>The type of the error for bad bzip2 data.</summary>
    internal const string Bzip2TypeName = "OSError";

    /// <summary>The type of every error liblzma reports, as <c>Modules/_lzmamodule.c</c> qualifies it.</summary>
    internal const string LzmaTypeName = "_lzma.LZMAError";

    /// <summary>What <c>bz2</c> raises for bad bzip2 data.</summary>
    /// <param name="error">What the shared decoder found.</param>
    internal static PythonException FromBzip2(CompressedDataException error) =>
        error.Error == CompressedDataError.Truncated ? Truncated() : new(Bzip2TypeName, "Invalid data stream");

    /// <summary>What <c>lzma</c> raises for bad xz or LZMA data.</summary>
    /// <param name="error">What the shared decoder found. Never <see cref="CompressedDataError.WindowTooLarge"/>: snip csv sets
    /// no maximum, and a file's text ends at <see cref="CompressedFile.MaximumDecompressedLength"/> before a window is full.</param>
    internal static PythonException FromLzma(CompressedDataException error) => error.Error switch
    {
        CompressedDataError.Truncated => Truncated(),
        CompressedDataError.UnsupportedFormat => new(LzmaTypeName, "Input format not supported by decoder"),
        CompressedDataError.UnsupportedOptions => new(LzmaTypeName, "Invalid or unsupported options"),
        CompressedDataError.UnsupportedFilter => new("NotImplementedError", $"snip csv cannot read .xz files that use filter 0x{error.FilterId:X2} yet"),
        _ => CorruptLzmaData(),
    };

    /// <summary>liblzma's <c>LZMA_DATA_ERROR</c>.</summary>
    internal static PythonException CorruptLzmaData() => new(LzmaTypeName, "Corrupt input data");

    /// <summary>The decompressed data is longer than snip holds in memory.</summary>
    /// <param name="maximumLength">The most bytes it may have.</param>
    internal static PythonException TooLong(int maximumLength) => new("MemoryError", $"the decompressed file is longer than {maximumLength} bytes");

    /// <summary>The file ends inside a stream.</summary>
    internal static PythonException Truncated() => new("EOFError", "Compressed file ended before the end-of-stream marker was reached");
}
