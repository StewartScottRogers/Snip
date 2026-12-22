using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Arguments.UnitTests.Input.Decompression;

/// <summary>Asserts which Python exception decompression raises.</summary>
internal static class PythonErrorAssert
{
    internal static void IsInvalidBzip2(Action decompress) => Raises("OSError", "Invalid data stream", decompress);

    internal static void IsCorruptLzma(Action decompress) => Raises("_lzma.LZMAError", "Corrupt input data", decompress);

    internal static void IsUnsupportedLzmaFormat(Action decompress) => Raises("_lzma.LZMAError", "Input format not supported by decoder", decompress);

    internal static void IsUnsupportedLzmaOptions(Action decompress) => Raises("_lzma.LZMAError", "Invalid or unsupported options", decompress);

    internal static void IsTruncated(Action decompress) => Raises("EOFError", "Compressed file ended before the end-of-stream marker was reached", decompress);

    internal static void Raises(string typeName, string message, Action decompress)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(decompress);
        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }
}
