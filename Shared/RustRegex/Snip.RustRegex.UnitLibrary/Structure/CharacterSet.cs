namespace Snip.RustRegex.Structure;

/// <summary>A set of Unicode code points, kept as the ranges it is made of.</summary>
public sealed class CharacterSet : IEquatable<CharacterSet>
{
    /// <summary>The last Unicode code point.</summary>
    public const int LastCodePoint = 0x10FFFF;

    // Ascending, with at least one code point between two ranges.
    private readonly (int First, int Last)[] ranges;

    private CharacterSet((int First, int Last)[] ranges) => this.ranges = ranges;

    /// <summary>The ranges, ascending: the first and last code point of each.</summary>
    public IReadOnlyList<(int First, int Last)> Ranges => ranges;

    /// <summary>Whether it holds nothing.</summary>
    public bool IsEmpty => ranges.Length == 0;

    /// <summary>How many code points it holds.</summary>
    public int Count => ranges.Sum(range => range.Last - range.First + 1);

    /// <summary>The set of all code points in the ranges, which may come in any order and overlap.</summary>
    /// <param name="ranges">The first and last code point of each.</param>
    public static CharacterSet Of(params IEnumerable<(int First, int Last)> ranges)
    {
        (int First, int Last)[] sorted = [.. ranges];
        Array.Sort(sorted, (left, right) => left.First.CompareTo(right.First));
        int count = 0;
        foreach ((int first, int last) in sorted)
        {
            if (count > 0 && first <= sorted[count - 1].Last + 1)
            {
                sorted[count - 1].Last = Math.Max(sorted[count - 1].Last, last);
                continue;
            }

            sorted[count++] = (first, last);
        }

        return new CharacterSet(sorted[..count]);
    }

    /// <summary>Whether it holds a code point.</summary>
    /// <param name="codePoint">The code point.</param>
    public bool Contains(int codePoint)
    {
        int next = Array.BinarySearch(ranges, (codePoint + 1, 0));

        // The search gives the complement of the first range that starts after the code point.
        return next < -1 && ranges[~next - 1].Last >= codePoint;
    }

    /// <summary>Every code point up to <paramref name="last"/> that it does not hold.</summary>
    /// <param name="last">The last code point there is.</param>
    public CharacterSet Complement(int last)
    {
        List<(int First, int Last)> gaps = [];
        int next = 0;
        foreach ((int first, int end) in ranges)
        {
            if (first > next)
            {
                gaps.Add((next, first - 1));
            }

            next = end + 1;
        }

        if (next <= last)
        {
            gaps.Add((next, last));
        }

        return new CharacterSet([.. gaps]);
    }

    /// <summary>It without some characters.</summary>
    /// <param name="characters">The characters to leave out.</param>
    public CharacterSet Without(string characters) =>
        characters.Any(character => Contains(character))
            ? Of([.. Complement(LastCodePoint).Ranges, .. characters.Select(character => ((int)character, (int)character))]).Complement(LastCodePoint)
            : this;

    /// <inheritdoc/>
    public bool Equals(CharacterSet? other) => other is not null && (ReferenceEquals(this, other) || ranges.AsSpan().SequenceEqual(other.ranges));

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as CharacterSet);

    /// <inheritdoc/>
    public override int GetHashCode() => ranges.Aggregate(0, HashCode.Combine);
}
