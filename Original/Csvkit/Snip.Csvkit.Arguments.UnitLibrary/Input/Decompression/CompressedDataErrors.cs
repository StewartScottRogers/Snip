using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>
/// The exceptions CPython 3.14.11's <c>bz2</c> and <c>lzma</c> modules raise while reading a file
/// (<c>catch_bz2_error</c> in <c>Modules/_bz2module.c</c>, <c>catch_lzma_error</c> in <c>Modules/_lzmamodule.c</c> and
/// <c>DecompressReader.read</c> in <c>Lib/compression/_common/_streams.py</c>), and snip's own two limits.
/// </summary>
internal static class CompressedDataErrors
{
    /// <summary>The type of the error for bad bzip2 data.</summary>
    internal const string Bzip2TypeName = "OSError";

    /// <summary>The type of every error liblzma reports, as <c>Modules/_lzmamodule.c</c> qualifies it.</summary>
    internal const string LzmaTypeName = "_lzma.LZMAError";

    /// <summary>The file ends inside a stream.</summary>
    internal static PythonException Truncated() => new("EOFError", "Compressed file ended before the end-of-stream marker was reached");

    /// <summary>libbz2's <c>BZ_DATA_ERROR</c> and <c>BZ_DATA_ERROR_MAGIC</c>.</summary>
    internal static PythonException InvalidBzip2Data() => new(Bzip2TypeName, "Invalid data stream");

    /// <summary>liblzma's <c>LZMA_DATA_ERROR</c>.</summary>
    internal static PythonException CorruptLzmaData() => new(LzmaTypeName, "Corrupt input data");

    /// <summary>liblzma's <c>LZMA_FORMAT_ERROR</c>.</summary>
    internal static PythonException UnsupportedLzmaFormat() => new(LzmaTypeName, "Input format not supported by decoder");

    /// <summary>liblzma's <c>LZMA_OPTIONS_ERROR</c>.</summary>
    internal static PythonException UnsupportedLzmaOptions() => new(LzmaTypeName, "Invalid or unsupported options");

    /// <summary>An xz filter liblzma decodes and snip does not yet: Delta or a branch converter.</summary>
    /// <param name="filterId">The filter's ID.</param>
    internal static PythonException UnportedXzFilter(long filterId) => new("NotImplementedError", $"snip csv cannot read .xz files that use filter 0x{filterId:X2} yet");

    /// <summary>The decompressed data is longer than snip holds in memory.</summary>
    /// <param name="maximumLength">The most bytes it may have.</param>
    internal static PythonException TooLong(int maximumLength) => new("MemoryError", $"the decompressed file is longer than {maximumLength} bytes");
}
