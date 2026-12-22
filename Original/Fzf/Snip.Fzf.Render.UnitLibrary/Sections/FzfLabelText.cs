using System.Text;
using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// The first line of a text with colour codes, printed as fzf 0.76.0's <c>ansiLabelPrinter</c> (<c>src/terminal.go</c>, MIT)
/// prints a separator or an <c>--info-command</c>'s output.
/// </summary>
/// <param name="item">The text and its colours.</param>
/// <param name="settings">The list options, whose tab stop and ellipsis labels share.</param>
internal sealed class FzfLabelText(FzfListItem item, FzfListSettings settings)
{
    private readonly Rune[] runes = [.. item.Text.EnumerateRunes()];

    /// <summary>The columns the text takes.</summary>
    public int Width { get; } = FzfRowText.WidthWithLimit([.. item.Text.EnumerateRunes()], settings.Tabstop, int.MaxValue);

    /// <summary>Reads a label's text.</summary>
    public static FzfLabelText Parse(string text, FzfListSettings settings) => new(FzfAnsiLines.FirstLine(text), settings);

    /// <summary>Prints the text, cut to <paramref name="limit"/> columns: behind the ellipsis when it has no colours or tabs, bare otherwise.</summary>
    public void Write(FzfRowWriter writer, int limit, CellStyle style)
    {
        bool isPlain = item.Colours.Count == 0 && !item.Text.Contains('\t');
        if (Width > limit && isPlain)
        {
            (Rune[] ellipsis, int ellipsisWidth) = FzfRowText.Truncate(settings.Ellipsis, limit);
            writer.Write(string.Concat(Fitting(limit - ellipsisWidth).Concat(ellipsis)), style);
            return;
        }

        WriteFitting(writer, limit, style);
    }

    /// <summary>Prints the text over and over to fill <paramref name="limit"/> columns, the last time cut.</summary>
    public void WriteRepeated(FzfRowWriter writer, int limit, CellStyle style)
    {
        for (int left = limit; left > 0; left -= Width)
        {
            WriteFitting(writer, left, style);
        }
    }

    private void WriteFitting(FzfRowWriter writer, int limit, CellStyle style)
    {
        FzfFittedText fitted = new(Width > limit ? Fitting(limit) : runes, FzfSectionText.OffsetsOf(item, style, settings.Colored), 0);
        FzfSingleLineRowPainter.WriteColoured(writer, fitted, style, settings.Tabstop);
    }

    private Rune[] Fitting(int limit) => FzfRowText.TrimRight(runes, settings.Tabstop, limit);
}
