namespace Snip.Decompression.UnitTests;

/// <summary>Asserts what a decoder finds wrong.</summary>
internal static class DataErrorAssert
{
    internal static void IsCorrupt(Action decompress) => Is(CompressedDataError.Corrupt, decompress);

    internal static void IsTruncated(Action decompress) => Is(CompressedDataError.Truncated, decompress);

    internal static void IsUnsupportedFormat(Action decompress) => Is(CompressedDataError.UnsupportedFormat, decompress);

    internal static void IsUnsupportedOptions(Action decompress) => Is(CompressedDataError.UnsupportedOptions, decompress);

    internal static void IsUnsupportedFilter(long filterId, Action decompress) =>
        Assert.AreEqual(filterId, Is(CompressedDataError.UnsupportedFilter, decompress).FilterId);

    internal static CompressedDataException Is(CompressedDataError error, Action decompress)
    {
        CompressedDataException exception = Assert.ThrowsExactly<CompressedDataException>(decompress);
        Assert.AreEqual(error, exception.Error);
        return exception;
    }
}
