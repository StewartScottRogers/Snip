namespace Snip.GoRegex;

/// <summary>A set of Unicode code points kept as sorted, merged ranges, as Go's <c>regexp/syntax</c> keeps a character class.</summary>
internal sealed class GoRegexRuneSet
{
    /// <summary>The highest Unicode code point.</summary>
    public const int MaxRune = 0x10FFFF;

    private const int AsciiCount = 128;

    private readonly List<(int Lo, int Hi)> _ranges;
    private readonly ulong _asciiLow;
    private readonly ulong _asciiHigh;

    private GoRegexRuneSet(List<(int Lo, int Hi)> ranges)
    {
        _ranges = ranges;
        UInt128 ascii = UInt128.Zero;
        foreach ((int lo, int hi) in ranges.TakeWhile(range => range.Lo < AsciiCount))
        {
            ascii |= AsciiUpTo(hi) & ~AsciiUpTo(lo - 1);
        }

        _asciiLow = (ulong)ascii;
        _asciiHigh = (ulong)(ascii >> 64);
    }

    // One set for all the steps that take the same letter keeps a large program's sets in the processor's cache.
    private static GoRegexRuneSet[] AsciiSingles { get; } = [.. Enumerable.Range(0, AsciiCount).Select(rune => new GoRegexRuneSet([(rune, rune)]))];

    /// <summary>Gets the set of nothing.</summary>
    public static GoRegexRuneSet Empty { get; } = new([]);

    /// <summary>Gets a value indicating whether it holds just one code point.</summary>
    public bool IsSingle => _ranges.Count == 1 && _ranges[0].Lo == _ranges[0].Hi;

    /// <summary>Gets the ranges, sorted and merged.</summary>
    public IReadOnlyList<(int Lo, int Hi)> Ranges => _ranges;

    /// <summary>Makes a set from ranges in any order, overlapping or not.</summary>
    /// <param name="ranges">The inclusive ranges.</param>
    /// <returns>The set.</returns>
    public static GoRegexRuneSet Of(IEnumerable<(int Lo, int Hi)> ranges)
    {
        List<(int Lo, int Hi)> merged = [];
        foreach ((int lo, int hi) in ranges.OrderBy(range => range.Lo))
        {
            if (merged.Count > 0 && lo <= merged[^1].Hi + 1)
            {
                merged[^1] = (merged[^1].Lo, Math.Max(merged[^1].Hi, hi));
            }
            else
            {
                merged.Add((lo, hi));
            }
        }

        return new(merged);
    }

    /// <summary>Makes a set of one code point.</summary>
    /// <param name="rune">The code point.</param>
    /// <returns>The set.</returns>
    public static GoRegexRuneSet Single(int rune) => (uint)rune < AsciiCount ? AsciiSingles[rune] : new([(rune, rune)]);

    /// <summary>Makes a set of one code point and those that fold to it, as Go reads a literal under <c>(?i)</c>.</summary>
    /// <param name="rune">The code point.</param>
    /// <returns>The set.</returns>
    public static GoRegexRuneSet FoldedSingle(int rune) =>
        GoRegexCaseOrbits.ByRune.TryGetValue(rune, out int[]? orbit) ? Of(orbit.Select(member => (member, member))) : Single(rune);

    /// <summary>Gives every code point this set leaves out.</summary>
    /// <returns>The complement within 0 to <see cref="MaxRune"/>.</returns>
    public GoRegexRuneSet Negate()
    {
        List<(int Lo, int Hi)> complement = [];
        int next = 0;
        foreach ((int lo, int hi) in _ranges)
        {
            if (lo > next)
            {
                complement.Add((next, lo - 1));
            }

            next = hi + 1;
        }

        if (next <= MaxRune)
        {
            complement.Add((next, MaxRune));
        }

        return new(complement);
    }

    /// <summary>Adds every code point that is a simple case fold of one in the set, as Go does under <c>(?i)</c>.</summary>
    /// <returns>The folded set.</returns>
    public GoRegexRuneSet Fold()
    {
        List<(int Lo, int Hi)> folded = [.. _ranges];
        foreach (KeyValuePair<int, int[]> orbit in GoRegexCaseOrbits.ByRune)
        {
            if (Contains(orbit.Key))
            {
                folded.AddRange(orbit.Value.Select(rune => (rune, rune)));
            }
        }

        return Of(folded);
    }

    /// <summary>Tells whether the set holds a code point.</summary>
    /// <param name="rune">The code point.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public bool Contains(int rune) => (uint)rune < AsciiCount ? ((rune < 64 ? _asciiLow : _asciiHigh) >> rune & 1) != 0 : FindsRangeOf(rune);

    private static UInt128 AsciiUpTo(int rune) => rune >= AsciiCount - 1 ? UInt128.MaxValue : (UInt128.One << (rune + 1)) - 1;

    private bool FindsRangeOf(int rune)
    {
        int low = 0;
        int high = _ranges.Count - 1;
        while (low <= high)
        {
            int middle = (low + high) / 2;
            if (rune > _ranges[middle].Hi)
            {
                low = middle + 1;
            }
            else if (rune < _ranges[middle].Lo)
            {
                high = middle - 1;
            }
            else
            {
                return true;
            }
        }

        return false;
    }
}
