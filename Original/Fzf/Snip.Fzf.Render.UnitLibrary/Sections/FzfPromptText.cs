using System.Text;
using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// The prompt as fzf 0.76.0's <c>parsePrompt</c> (<c>src/terminal.go</c>, MIT) reads it: its first line, its colour codes
/// taken out, and the part drawn without the prompt's attributes, so that trailing spaces are not underlined.
/// </summary>
/// <param name="item">The prompt's text and colours.</param>
/// <param name="tabstop">The columns between tab stops.</param>
internal sealed class FzfPromptText(FzfListItem item, int tabstop)
{
    private const string GoWhiteSpace = " \t\n\f\r";

    /// <summary>The columns the whole prompt takes, fzf's <c>promptLen</c>.</summary>
    public int Width { get; } = FzfRowText.WidthWithLimit([.. item.Text.EnumerateRunes()], tabstop, int.MaxValue);

    /// <summary>Reads a <c>--prompt</c> value.</summary>
    public static FzfPromptText Parse(string prompt, int tabstop) => new(FzfAnsiLines.FirstLine(prompt), tabstop);

    /// <summary>Draws the prompt, cut as a list line is when it is wider than the row less one column and the scroll bar's.</summary>
    public void Write(FzfRowWriter writer, int maxWidth, CellStyle style, FzfListSettings settings)
    {
        if (maxWidth <= 0)
        {
            return;
        }

        IReadOnlyList<FzfColourOffset> offsets = [.. FzfSectionText.OffsetsOf(item, style, settings.Colored), .. PlainEnd(style)];
        FzfFittedText fitted = new FzfHorizontalScroll(settings, maxWidth).FitUnmatched(new FzfFittedText([.. item.Text.EnumerateRunes()], offsets, 0));
        FzfColouredTextWriter.Write(writer, fitted, style, settings.Tabstop);
    }

    /// <summary>
    /// The stretch without attributes: what follows the last colour, or the trailing white space of a prompt without
    /// colours. fzf finds it in bytes and uses it as rune indices, so after a character of several bytes it starts too
    /// far right and the trailing spaces keep the prompt's attributes.
    /// </summary>
    private IEnumerable<FzfColourOffset> PlainEnd(CellStyle style)
    {
        int end = Encoding.UTF8.GetByteCount(item.Text);
        int start = item.Colours.Count > 0
            ? item.Colours[^1].Range.End
            : Encoding.UTF8.GetByteCount(item.Text.TrimEnd(GoWhiteSpace.ToCharArray()));
        return start < end ? [new FzfColourOffset(start, end, style with { Attributes = CellAttributes.None }, false)] : [];
    }
}
