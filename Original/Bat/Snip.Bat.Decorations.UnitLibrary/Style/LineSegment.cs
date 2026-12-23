namespace Snip.Bat.Decorations.Style;

/// <summary>
/// One stretch of a line: text painted in one style, or an escape sequence of the input's own, which is written as
/// it is and takes no columns.
/// </summary>
/// <param name="Text">The text, tabs already expanded, or the raw escape sequence.</param>
/// <param name="Paint">Writes a piece of the text in its style, or <see langword="null"/> for an escape sequence.</param>
public sealed record LineSegment(string Text, Func<string, string>? Paint)
{
    /// <summary>
    /// Gets what ends the hyperlink the text stands in, or nothing. As in bat, it follows the text of an unbroken
    /// line and precedes each break of a wrapped one, but does not follow a wrapped stretch's last piece.
    /// </summary>
    public string HyperlinkEnd { get; init; } = string.Empty;
}
