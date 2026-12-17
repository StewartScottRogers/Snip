namespace Snip.Bat.Paging.Ranges;

/// <summary>
/// The lines <c>--highlight-line</c> (<c>-H</c>, repeatable) marks, as bat 0.27.0's <c>HighlightedLineRanges</c>.
/// Highlighting is colour only: with colour off the output is the same bytes as without <c>-H</c>.
/// </summary>
/// <param name="Ranges">The ranges to highlight.</param>
public sealed record HighlightedLineRanges(LineRanges Ranges)
{
    /// <summary>No line highlighted: what bat does when no <c>-H</c> is given.</summary>
    public static HighlightedLineRanges None { get; } = new(LineRanges.None);

    /// <summary>
    /// Parses every <c>-H</c> value in order; with none given, no line is highlighted.
    /// </summary>
    /// <param name="values">The values, in the order given on the command line.</param>
    /// <param name="highlighted">The highlighted ranges, or <see cref="None"/> when a value does not parse.</param>
    /// <param name="error">The first bad value's message (bat prints it after <c>[bat error]: </c> and exits 1).</param>
    /// <returns><see langword="true"/> when every value parses.</returns>
    public static bool TryParse(IReadOnlyList<string> values, out HighlightedLineRanges highlighted, out string? error)
    {
        bool parses = LineRanges.TryParse(values, LineRanges.None, out LineRanges ranges, out error);
        highlighted = parses && values.Count > 0 ? new HighlightedLineRanges(ranges) : None;
        return parses;
    }

    /// <summary>
    /// Whether bat highlights <paramref name="line"/> (when colour is on).
    /// </summary>
    /// <param name="line">The line number.</param>
    /// <param name="maxBuffered">The highest line number read ahead so far, from the <c>-r</c> walk.</param>
    /// <returns><see langword="true"/> when the line is inside a highlighted range.</returns>
    public bool IsHighlighted(ulong line, MaxBufferedLineNumber maxBuffered) =>
        Ranges.Check(line, maxBuffered) == RangeCheckResult.InRange;
}
