namespace Snip.Ripgrep.Printer.Standard;

/// <summary>What the content writer needs to know about the line it writes, beyond its bytes.</summary>
/// <param name="IsContext">Whether the line is a context line.</param>
/// <param name="RecordedMatches">
/// The matches rg records for the line (after <c>-r</c>): every match when the output needs each match's position
/// (colour, <c>--column</c>, <c>-r</c>, <c>--vimgrep</c>, <c>-o</c>, <c>--stats</c>), otherwise none.
/// </param>
/// <param name="OriginalMatchCount">The number of recorded matches before <c>-r</c>, for <c>[Omitted long line with N matches]</c>.</param>
internal readonly record struct PrintedLine(bool IsContext, IReadOnlyList<MatchSpan> RecordedMatches, int OriginalMatchCount);
