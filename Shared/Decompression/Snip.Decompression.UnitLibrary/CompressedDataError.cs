namespace Snip.Decompression;

/// <summary>What is wrong with compressed data.</summary>
public enum CompressedDataError
{
    /// <summary>The data ends inside a stream.</summary>
    Truncated,

    /// <summary>The data is damaged: a field, a checksum or the compressed bits are wrong.</summary>
    Corrupt,

    /// <summary>The data is not in the format.</summary>
    UnsupportedFormat,

    /// <summary>The data uses options the format reserves.</summary>
    UnsupportedOptions,

    /// <summary>The xz data uses a filter that is not decoded yet: Delta or a branch converter.</summary>
    UnsupportedFilter,

    /// <summary>The data may copy from farther back than the decoder is allowed to remember.</summary>
    WindowTooLarge,

    /// <summary>The Zstandard frame needs a dictionary, and none is given.</summary>
    UnknownDictionary,

    /// <summary>A Zstandard block has the type the format reserves.</summary>
    ReservedBlockType,

    /// <summary>A Zstandard frame's checksum is not that of its bytes.</summary>
    WrongChecksum,

    /// <summary>A Zstandard frame holds more bytes than it declares.</summary>
    ContentSizeExceeded,

    /// <summary>A Zstandard frame holds fewer bytes than it declares.</summary>
    ContentSizeNotReached,
}
