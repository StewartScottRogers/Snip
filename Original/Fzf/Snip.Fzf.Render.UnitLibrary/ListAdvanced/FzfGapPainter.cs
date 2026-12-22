using System.Text;
using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>
/// Draws a line of the gap after a result, as fzf 0.76.0's <c>renderGapLine</c> does (<c>src/terminal.go</c>, MIT): the
/// gutter, then the <c>--gap-line</c> text over and over on the gap's last line. The line always stops one column short.
/// </summary>
internal static class FzfGapPainter
{
    /// <summary>Draws the gap line at list line <paramref name="line"/>.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="row">The result the gap follows.</param>
    /// <param name="line">The list line.</param>
    /// <param name="isLast">Whether it is the gap's last line, which is filled.</param>
    /// <param name="settings">The list options.</param>
    public static void Paint(ScreenFrame frame, FzfListRow row, int line, bool isLast, FzfAdvancedListSettings settings)
    {
        FzfRowWriter writer = new(frame, row.FrameRowOf(line), row.Area.Left, row.Area.Columns);
        CellStyle plain = FzfRowStyles.Plain(row.Styles);
        FzfGutter.Write(writer, settings, row.Styles, false, false);
        writer.Write(settings.List.MarkerBlank, plain);
        if (isLast)
        {
            FillWithGapLine(writer, row, row.Area.Columns - settings.SignColumns - 1, settings);
        }

        writer.Fill(row.Area.Columns - row.View.ScrollbarColumns, plain);
    }

    private static void FillWithGapLine(FzfRowWriter writer, FzfListRow row, int columns, FzfAdvancedListSettings settings)
    {
        FzfListItem gapLine = FzfListItem.FromAnsi(settings.GapLine);
        Rune[] runes = [.. gapLine.Text.EnumerateRunes()];
        int tabstop = settings.List.Tabstop;
        CellStyle style = row.Styles.GapLine;
        FzfRowPalette palette = new(style, style, style, FzfTextAttributes.None, false, settings.List.Colored);
        IReadOnlyList<FzfColourOffset> offsets = FzfRowColours.Of(gapLine, [], [], palette);
        int width = FzfRowText.WidthWithLimit(runes, tabstop, int.MaxValue);
        for (int left = width == 0 ? 0 : columns; left > 0; left -= width)
        {
            Rune[] shown = width > left ? FzfRowText.TrimRight(runes, tabstop, left) : runes;
            FzfColouredTextWriter.Write(writer, new FzfLinePart(new FzfFittedText(shown, offsets, 0), 0), style, tabstop);
        }
    }
}
