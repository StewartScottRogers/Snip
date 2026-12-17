namespace Snip.Ripgrep.Printer.Standard;

/// <summary>One line the searcher hands the printer: a matching line or a context line.</summary>
/// <param name="LineNumber">The line's 1-based number in its file.</param>
/// <param name="AbsoluteOffset">The offset of the line's first byte in its file.</param>
/// <param name="Bytes">The line's bytes, with its line terminator when it has one.</param>
/// <param name="Matches">The matches in the line, in order; empty for a context line.</param>
/// <param name="IsContext">Whether the line is context (<c>-A</c>, <c>-B</c>, <c>-C</c>) rather than a match.</param>
public sealed record SearchedLine(long LineNumber, long AbsoluteOffset, byte[] Bytes, IReadOnlyList<MatchSpan> Matches, bool IsContext = false);
