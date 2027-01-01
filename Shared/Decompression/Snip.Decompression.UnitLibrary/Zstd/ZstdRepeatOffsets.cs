namespace Snip.Decompression.Zstd;

/// <summary>The last three offsets of a frame's matches, which a sequence may name in place of an offset (RFC 8878, 3.1.1.5).</summary>
internal sealed class ZstdRepeatOffsets
{
    private const uint Repeats = 3;

    private uint first = 1;
    private uint second = 4;
    private uint third = 8;

    /// <summary>Gives the offset a sequence's offset value means, and remembers it.</summary>
    /// <param name="value">The value, at least 1: up to 3 names an earlier offset, more is the offset plus 3.</param>
    /// <param name="hasNoLiterals">Whether no literals come before the match, which shifts which earlier offset is named.</param>
    /// <returns>The offset, at least 1.</returns>
    /// <exception cref="CompressedDataException">The value means an offset of zero.</exception>
    internal uint Resolve(uint value, bool hasNoLiterals)
    {
        if (value > Repeats)
        {
            return Remember(value - Repeats, keepsThird: false);
        }

        uint index = value - 1 + (hasNoLiterals ? 1u : 0u);
        return index switch
        {
            0 => first,
            1 => Remember(second, keepsThird: true),
            2 => Remember(third, keepsThird: false),
            _ => first > 1 ? Remember(first - 1, keepsThird: false) : throw CompressedDataException.Corrupt(),
        };
    }

    private uint Remember(uint offset, bool keepsThird)
    {
        third = keepsThird ? third : second;
        second = first;
        first = offset;
        return offset;
    }
}
