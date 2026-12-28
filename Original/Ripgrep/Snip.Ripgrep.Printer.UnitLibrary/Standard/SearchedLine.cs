namespace Snip.Ripgrep.Printer.Standard;

/// <summary>One line the searcher hands the printer: a matching line, a context line, or all the lines of matches that cross or share lines (<c>-U</c>).</summary>
/// <param name="LineNumber">The 1-based number in its file of the line, or of the first of several.</param>
/// <param name="AbsoluteOffset">The offset of the line's first byte in its file.</param>
/// <param name="Bytes">The line's bytes, with its line terminator when it has one; several lines follow one another.</param>
/// <param name="Matches">The matches in the line, in order; empty for a context line.</param>
/// <param name="IsContext">Whether the line is context (<c>-A</c>, <c>-B</c>, <c>-C</c>) rather than a match.</param>
public sealed record SearchedLine(long LineNumber, long AbsoluteOffset, byte[] Bytes, IReadOnlyList<MatchSpan> Matches, bool IsContext = false)
{
    /// <summary>Gets how many lines <see cref="Bytes"/> holds: one, except where matches cross lines.</summary>
    public int LineCount { get; init; } = 1;

    /// <summary>Gets whether no context separator precedes the line although lines are left out before it, because ripgrep's searcher reported no break.</summary>
    public bool FollowsGapWithoutBreak { get; init; }
}
