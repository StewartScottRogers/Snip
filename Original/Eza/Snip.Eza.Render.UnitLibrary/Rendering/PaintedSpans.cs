using System.Text;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Names;

namespace Snip.Eza.Render.Rendering;

/// <summary>Joins spans of text, each in its own style, the way eza 0.23.5 paints its permissions column.</summary>
/// <remarks>
/// Measured: between spans eza writes only <see cref="AnsiStyle.Infix"/>, and one reset after the last painted span
/// (<c>ESC[1;90m-ESC[0maESC[1;33mrESC[90m--ESC[0m</c>).
/// </remarks>
internal static class PaintedSpans
{
    /// <summary>Joins the spans into one cell.</summary>
    /// <param name="spans">Each span's text and style, in order.</param>
    /// <param name="from">The style in force before the first span; plain when left out.</param>
    /// <returns>The painted text and its display width.</returns>
    internal static GridCell Join(IEnumerable<(string Text, AnsiStyle Style)> spans, AnsiStyle? from = null)
    {
        StringBuilder text = new();
        StringBuilder plain = new();
        AnsiStyle previous = from ?? AnsiStyle.Plain;
        foreach ((string span, AnsiStyle style) in spans)
        {
            text.Append(AnsiStyle.Infix(previous, style)).Append(span);
            plain.Append(span);
            previous = style;
        }

        text.Append(AnsiStyle.Infix(previous, AnsiStyle.Plain));
        return new GridCell(text.ToString(), NameWidth.Of(plain.ToString()));
    }

    /// <summary>Paints one span as a whole cell.</summary>
    /// <param name="text">The cell's text.</param>
    /// <param name="style">Its style.</param>
    /// <returns>The painted text and its display width.</returns>
    internal static GridCell Paint(string text, AnsiStyle style) => Join([(text, style)]);
}
