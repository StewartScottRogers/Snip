namespace Snip.Bat.Decorations.Style;

/// <summary>
/// One line of the input as <see cref="StylePrinter"/> lays it out: its stretches in order, and the padding a
/// highlighted line (<c>-H</c>) is filled to the terminal's width with.
/// </summary>
/// <param name="Segments">The line's stretches, its terminator included when it has one.</param>
/// <param name="PaintPadding">Paints that many columns of padding, or <see langword="null"/> for a line without padding.</param>
public sealed record StyledLine(IReadOnlyList<LineSegment> Segments, Func<int, string>? PaintPadding)
{
    /// <summary>Gets a value indicating whether the line ends in a line feed.</summary>
    public bool EndsWithLineFeed => Segments.Count > 0 && Segments[^1].Text.EndsWith('\n');

    /// <summary>
    /// A line without colour or escape sequences.
    /// </summary>
    /// <param name="text">The line, with or without its terminator.</param>
    /// <returns>The line as one stretch.</returns>
    public static StyledLine Plain(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new StyledLine([new LineSegment(text, static piece => piece)], null);
    }
}
