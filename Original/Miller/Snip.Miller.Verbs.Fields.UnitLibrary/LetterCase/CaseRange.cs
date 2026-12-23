namespace Snip.Miller.Verbs.Fields.LetterCase;

/// <summary>Letters at equal steps whose other case lies at the same distance.</summary>
/// <param name="First">The first letter's code point.</param>
/// <param name="Last">The last letter's code point.</param>
/// <param name="Step">The distance between one letter and the next.</param>
/// <param name="Distance">What to add to a letter's code point for its other case.</param>
internal readonly record struct CaseRange(int First, int Last, int Step, int Distance)
{
    /// <summary>Maps a code point with the range that holds it.</summary>
    /// <param name="ranges">The ranges, by code point.</param>
    /// <param name="codePoint">The code point.</param>
    /// <returns>Its other case, or itself when no range holds it.</returns>
    public static int Map(ReadOnlySpan<CaseRange> ranges, int codePoint)
    {
        int low = 0;
        int high = ranges.Length;
        while (low < high)
        {
            int middle = (low + high) / 2;
            (low, high) = ranges[middle].Last < codePoint ? (middle + 1, high) : (low, middle);
        }

        return low < ranges.Length && ranges[low].Holds(codePoint) ? codePoint + ranges[low].Distance : codePoint;
    }

    private bool Holds(int codePoint) => codePoint >= this.First && (codePoint - this.First) % this.Step == 0;
}
