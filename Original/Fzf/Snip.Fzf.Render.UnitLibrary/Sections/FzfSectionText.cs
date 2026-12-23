using System.Text;
using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>The cuts and colours of section text, as fzf 0.76.0's <c>trimRight</c> and <c>printHighlighted</c> (<c>src/terminal.go</c>, MIT) make them without a match.</summary>
internal static class FzfSectionText
{
    /// <summary><c>trimRight</c>: the graphemes of <paramref name="text"/> that fit in <paramref name="width"/> columns from the left.</summary>
    public static string Fitting(string text, int tabstop, int width)
    {
        Rune[] runes = [.. text.EnumerateRunes()];
        int overflow = FzfRowText.Measure(runes, 0, tabstop, width).OverflowIndex;
        return overflow < 0 ? text : string.Concat(runes[..overflow]);
    }

    /// <summary>The coloured stretches of <paramref name="item"/> over <paramref name="style"/>.</summary>
    public static IReadOnlyList<FzfColourOffset> OffsetsOf(FzfListItem item, CellStyle style, bool colored) =>
        FzfRowColours.Of(item, [], [], new FzfRowPalette(style, style, style, FzfTextAttributes.None, false, colored));

    /// <summary>
    /// Draws one header or footer line after <paramref name="indent"/> plain columns, cut as a list line is. As fzf prints them,
    /// the plain columns run past a window narrower than they are, over the border beside it.
    /// </summary>
    /// <param name="window">The section's window.</param>
    /// <param name="line">The window's line to draw on.</param>
    /// <param name="item">The text.</param>
    /// <param name="indent">The columns left blank before it.</param>
    /// <param name="maxWidth">The columns the text has.</param>
    /// <param name="style">The section's text style.</param>
    /// <param name="settings">The list options, whose ellipsis, tab stop and scrolling sections share.</param>
    public static void WriteLine(FzfSectionWindow window, int line, FzfListItem item, int indent, int maxWidth, CellStyle style, FzfListSettings settings)
    {
        FzfRowWriter writer = window.Clear(line);
        writer.Fill(indent, window.Plain);
        FrameText.Print(window.Frame, window.RowOf(line), Math.Min(window.Area.Left, window.Frame.Size.Columns - 1), new string(' ', indent), window.Plain);
        if (maxWidth > 0)
        {
            FzfFittedText fitted = FzfHorizontalScroll.Fit([.. item.Text.EnumerateRunes()], OffsetsOf(item, style, settings.Colored), false, maxWidth, settings);
            FzfSingleLineRowPainter.WriteColoured(writer, fitted, style, settings.Tabstop);
        }
    }
}
