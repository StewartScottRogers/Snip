namespace Snip.Bat.Decorations.Style;

/// <summary>
/// The colours of the decorations, bat 0.27.0's <c>Colors</c> (src/printer.rs): the grid, the rule and the line
/// numbers share the theme's gutter colour, and the header's values are bold.
/// </summary>
/// <param name="GutterCode">The gutter colour's ANSI code (<c>38;5;238</c>), or <see langword="null"/> for the terminal's own colour.</param>
/// <param name="BoldHeaderValues">Whether the file name and size are bold, as they are whenever colour is on.</param>
public sealed record DecorationColours(string? GutterCode, bool BoldHeaderValues)
{
    /// <summary>Gets the decorations without colour.</summary>
    public static DecorationColours None { get; } = new(null, false);

    /// <summary>
    /// Writes text in an ANSI style as bat's <c>nu_ansi_term</c> does: the codes are written around empty text too.
    /// </summary>
    /// <param name="code">The style's ANSI codes, or <see langword="null"/> for no style.</param>
    /// <param name="text">The text.</param>
    /// <returns>The text, with its escape sequences when there is a style.</returns>
    public static string Paint(string? code, string text) => code is null ? text : $"\u001b[{code}m{text}\u001b[0m";

    /// <summary>Paints a piece of the grid, the rule or a line number.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The painted text.</returns>
    public string PaintGutter(string text) => Paint(GutterCode, text);

    /// <summary>Paints the header's file name or size.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The painted text.</returns>
    public string PaintHeaderValue(string text) => Paint(BoldHeaderValues ? "1" : null, text);
}
