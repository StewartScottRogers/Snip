namespace Snip.Bat.Paging.Ranges;

/// <summary>
/// The lines <c>--line-range</c> (<c>-r</c>, repeatable) selects: the union of its ranges, translated from bat 0.27.0's
/// <c>LineRanges</c> (<c>src/line_range.rs</c>).
/// </summary>
public sealed class LineRanges
{
    private readonly LineRange[] ranges;
    private readonly ulong largestAbsoluteUpperBound;
    private readonly ulong smallestOffsetFromEnd;

    private LineRanges(LineRange[] ranges)
    {
        this.ranges = ranges;
        largestAbsoluteUpperBound = LargestAbsoluteUpper(ranges);
        ulong[] offsets = OffsetsFromEnd(ranges);
        smallestOffsetFromEnd = offsets.Length == 0 ? 0 : offsets.Min();
        LargestOffsetFromEnd = offsets.Length == 0 ? 0 : offsets.Max();
    }

    /// <summary>Every line: what bat shows when no <c>-r</c> is given.</summary>
    public static LineRanges All { get; } = new([LineRange.All]);

    /// <summary>No line: what bat highlights when no <c>-H</c> is given.</summary>
    public static LineRanges None { get; } = new([]);

    /// <summary>
    /// The largest number of lines any bound counts back from the last line; bat reads this many lines ahead
    /// (plus one) before it decides whether a line is in range.
    /// </summary>
    public ulong LargestOffsetFromEnd { get; }

    /// <summary>The union of <paramref name="ranges"/>.</summary>
    /// <param name="ranges">The ranges.</param>
    /// <returns>The line ranges.</returns>
    public static LineRanges Create(IEnumerable<LineRange> ranges)
    {
        ArgumentNullException.ThrowIfNull(ranges);
        return new LineRanges([.. ranges]);
    }

    /// <summary>
    /// Parses every <c>-r</c> value in order; with none given, every line is selected.
    /// </summary>
    /// <param name="values">The values, in the order given on the command line.</param>
    /// <param name="ranges">The line ranges, or <see cref="All"/> when a value does not parse.</param>
    /// <param name="error">The first bad value's message (bat prints it after <c>[bat error]: </c> and exits 1).</param>
    /// <returns><see langword="true"/> when every value parses.</returns>
    public static bool TryParse(IReadOnlyList<string> values, out LineRanges ranges, out string? error) =>
        TryParse(values, All, out ranges, out error);

    /// <summary>
    /// Where <paramref name="line"/> falls, as bat's <c>LineRanges::check</c>.
    /// </summary>
    /// <param name="line">The line number.</param>
    /// <param name="maxBuffered">The highest line number read ahead so far.</param>
    /// <returns>The line's place against the ranges.</returns>
    public RangeCheckResult Check(ulong line, MaxBufferedLineNumber maxBuffered)
    {
        if (ranges.Any(range => range.IsInside(line, maxBuffered)))
        {
            return RangeCheckResult.InRange;
        }

        bool pastLastFromEnd = maxBuffered.IsFinal && line > LineRangeBound.FromEnd(smallestOffsetFromEnd).Resolve(maxBuffered.Value);
        return !pastLastFromEnd && line < largestAbsoluteUpperBound
            ? RangeCheckResult.BeforeOrBetweenRanges
            : RangeCheckResult.AfterLastRange;
    }

    /// <summary>Parses every value in order, giving <paramref name="whenNone"/> when there are none.</summary>
    /// <param name="values">The values.</param>
    /// <param name="whenNone">The ranges when no value is given.</param>
    /// <param name="ranges">The line ranges, or <paramref name="whenNone"/> when a value does not parse.</param>
    /// <param name="error">The first bad value's message, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when every value parses.</returns>
    internal static bool TryParse(IReadOnlyList<string> values, LineRanges whenNone, out LineRanges ranges, out string? error)
    {
        ArgumentNullException.ThrowIfNull(values);
        ranges = whenNone;
        error = null;
        if (values.Count == 0)
        {
            return true;
        }

        List<LineRange> parsed = [];
        foreach (string value in values)
        {
            if (!LineRange.TryParse(value, out LineRange range, out error))
            {
                return false;
            }

            parsed.Add(range);
        }

        ranges = new LineRanges([.. parsed]);
        return true;
    }

    private static ulong LargestAbsoluteUpper(LineRange[] ranges)
    {
        ulong[] uppers = [.. ranges.Where(range => !range.Upper.CountsFromEnd).Select(range => range.Upper.Value)];
        return uppers.Length == 0 ? ulong.MaxValue : uppers.Max();
    }

    private static ulong[] OffsetsFromEnd(LineRange[] ranges) =>
    [
        .. ranges.SelectMany(range => new[] { range.Lower, range.Upper })
            .Where(bound => bound.CountsFromEnd)
            .Select(bound => bound.Value),
    ];
}
