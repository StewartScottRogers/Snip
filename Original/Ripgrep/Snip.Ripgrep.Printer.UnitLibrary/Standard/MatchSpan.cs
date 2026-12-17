namespace Snip.Ripgrep.Printer.Standard;

/// <summary>One match inside a line: its byte range and, under <c>-r</c>, the bytes that replace it.</summary>
/// <param name="Start">The offset of the match's first byte within the line.</param>
/// <param name="End">The offset just past the match's last byte within the line.</param>
/// <param name="Replacement">The bytes printed in place of the match, or <see langword="null"/> to print the match itself.</param>
public readonly record struct MatchSpan(int Start, int End, byte[]? Replacement = null);
