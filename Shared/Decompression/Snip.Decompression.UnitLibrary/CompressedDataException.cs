namespace Snip.Decompression;

/// <summary>
/// Compressed data that cannot be decompressed. An <see cref="IOException"/>, so that code reading a
/// <see cref="DecompressedStream"/> sees a failed read.
/// </summary>
public sealed class CompressedDataException : IOException
{
    private CompressedDataException(CompressedDataError error, string message, long? filterId = null)
        : base(message)
    {
        Error = error;
        FilterId = filterId;
    }

    /// <summary>Gets what is wrong with the data.</summary>
    public CompressedDataError Error { get; }

    /// <summary>Gets the ID of the filter that is not decoded, for <see cref="CompressedDataError.UnsupportedFilter"/> alone.</summary>
    public long? FilterId { get; }

    internal static CompressedDataException Truncated() => new(CompressedDataError.Truncated, "The compressed data ends inside a stream.");

    internal static CompressedDataException Corrupt() => new(CompressedDataError.Corrupt, "The compressed data is damaged.");

    internal static CompressedDataException UnsupportedFormat() => new(CompressedDataError.UnsupportedFormat, "The data is not in the compressed format.");

    internal static CompressedDataException UnknownDictionary() => new(CompressedDataError.UnknownDictionary, "The compressed data needs a dictionary.");

    internal static CompressedDataException ReservedBlockType() => new(CompressedDataError.ReservedBlockType, "The compressed data has a block of the reserved type.");

    internal static CompressedDataException WrongChecksum() => new(CompressedDataError.WrongChecksum, "The checksum of the decompressed data is wrong.");

    internal static CompressedDataException ContentSizeExceeded() => new(CompressedDataError.ContentSizeExceeded, "The compressed data holds more bytes than it declares.");

    internal static CompressedDataException ContentSizeNotReached() => new(CompressedDataError.ContentSizeNotReached, "The compressed data holds fewer bytes than it declares.");

    internal static CompressedDataException UnsupportedOptions() => new(CompressedDataError.UnsupportedOptions, "The compressed data uses options the format reserves.");

    internal static CompressedDataException UnsupportedFilter(long filterId) =>
        new(CompressedDataError.UnsupportedFilter, $"The compressed data uses xz filter 0x{filterId:X2}, which is not decoded yet.", filterId);

    internal static CompressedDataException WindowTooLarge(long maximumSize) =>
        new(CompressedDataError.WindowTooLarge, $"The compressed data needs a window larger than {maximumSize} bytes.");
}
