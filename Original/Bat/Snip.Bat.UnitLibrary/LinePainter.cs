using Snip.Bat.Decorations.Style;
using Snip.Bat.Paging.Content;
using Snip.Bat.Themes.Engine;

namespace Snip.Bat;

/// <summary>Turns one line's styled runs into the stretches <see cref="StylePrinter"/> lays out, as the colour half of
/// bat's <c>InteractivePrinter::print_line</c> does: escape sequences of the input's own kept apart, tabs expanded, each
/// text painted in its style with the attributes those sequences left active written before it, and a line <c>-H</c>
/// marks painted on the theme's line highlight colour. One painter serves one input: attributes last across lines.</summary>
/// <param name="settings">The run's settings.</param>
/// <param name="lineHighlight">The theme's <c>lineHighlight</c> colour, or <see langword="null"/> when it has none.</param>
internal sealed class LinePainter(BatSettings settings, ThemeColour? lineHighlight)
{
    private const string UnderlineOn = "\u001b[4m";
    private const string UnderlineOff = "\u001b[24m";
    private const string UnderliningTheme = "ansi";

    private readonly ActiveAnsiAttributes attributes = new();

    /// <summary>Paints one line.</summary>
    /// <param name="regions">The line's runs of text.</param>
    /// <param name="marked">Whether <c>-H</c> marks the line; it shows in colour only.</param>
    /// <returns>The painted line.</returns>
    public StyledLine Paint(IReadOnlyList<StyledRegion> regions, bool marked)
    {
        if (Underlines(marked))
        {
            attributes.Update(UnderlineOn);
        }

        ThemeColour? background = marked ? lineHighlight : null;
        return new StyledLine(Segments(regions, background), background is ThemeColour colour ? width => PaintPadding(colour, width) : null);
    }

    private List<LineSegment> Segments(IReadOnlyList<StyledRegion> regions, ThemeColour? background)
    {
        List<LineSegment> segments = [];
        int cursor = 0;
        foreach (StyledRegion region in regions)
        {
            foreach (EscapeSequenceSegment stretch in EscapeSequenceScanner.Scan(region.Text))
            {
                string text = region.Text[stretch.Start..stretch.End];
                if (stretch.IsText)
                {
                    segments.Add(TextSegment(region.Style, TabExpander.Expand(text, settings.Content.TabWidth, ref cursor), background));
                }
                else
                {
                    segments.Add(new LineSegment(text, null));
                    attributes.Update(text);
                }
            }
        }

        return segments;
    }

    // Reads the attributes now, because a later sequence on the line changes them before the text is written.
    private LineSegment TextSegment(ThemeStyle style, string text, ThemeColour? background)
    {
        string active = attributes.ToString();
        return new LineSegment(text, piece => PaintText(style, active + piece, background)) { HyperlinkEnd = attributes.HyperlinkEnd };
    }

    /// <summary>What follows a line: the <c>ansi</c> theme underlines a marked line, having no colour to put behind it,
    /// and ends the underline after the line feed.</summary>
    /// <param name="marked">Whether <c>-H</c> marks the line.</param>
    /// <returns>The escape sequence, or nothing.</returns>
    public string AfterLine(bool marked)
    {
        if (!Underlines(marked))
        {
            return string.Empty;
        }

        attributes.Update(UnderlineOff);
        return UnderlineOff;
    }

    // bat asks for the theme by the name it was given, so the deprecated ansi-light and ansi-dark do not underline.
    private bool Underlines(bool marked) => marked && settings.ThemeName == UnderliningTheme;

    private string PaintText(ThemeStyle style, string text, ThemeColour? background) =>
        TerminalEscapes.Paint(style, text, settings.TrueColour, settings.Coloured, settings.ItalicText, background);

    private string PaintPadding(ThemeColour background, int width) =>
        DecorationColours.Paint(TerminalEscapes.ColourCode(background, settings.TrueColour, 40, "48"), new string(' ', width));
}
