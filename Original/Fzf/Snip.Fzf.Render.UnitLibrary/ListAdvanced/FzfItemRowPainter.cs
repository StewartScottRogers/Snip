using System.Text;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>
/// Draws one result on as many lines as it takes, then its gap, as fzf 0.76.0's <c>printItem</c> and
/// <c>printHighlighted</c> do (<c>src/terminal.go</c>, MIT).
/// </summary>
/// <param name="settings">The list options.</param>
/// <param name="view">What the list shows; its results are the ones given to be drawn, in the same order.</param>
internal sealed class FzfItemRowPainter(FzfAdvancedListSettings settings, FzfAdvancedListView view)
{
    /// <summary>Draws <paramref name="row"/> and the gap after it into <paramref name="frame"/>, as far as the list has rows.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="row">The result to draw.</param>
    /// <returns>The list lines it took, at least 1.</returns>
    public int Paint(ScreenFrame frame, FzfListRow row)
    {
        int textLines = PaintText(frame, row);
        int gap = Math.Min(settings.Gap, row.Area.Rows - row.Line - textLines);
        for (int line = 0; line < gap; line++)
        {
            FzfGapPainter.Paint(frame, row, row.Line + textLines + line, line == settings.Gap - 1, settings);
        }

        return textLines + gap;
    }

    private int PaintText(ScreenFrame frame, FzfListRow row)
    {
        FzfAdvancedListItem item = view.Items[row.Index];
        Rune[] runes = [.. row.Item.Text.EnumerateRunes()];
        FzfRowLook look = FzfRowLook.Of(row, item.IsMatched, view.IsJumping, settings);
        IReadOnlyList<FzfColourOffset> stretches = FzfItemStretches.Of(row.Item, runes, look.Palette);
        FzfFreezeSplit split = FzfFreezeSplit.Of(runes, item.Fields, settings);
        FzfVisibleLines visible = FzfVisibleLines.Of(runes, row, settings);
        int count = visible.Lines.Count;
        bool isContinued = visible.StartsContinued;
        for (int index = 0; index < count; index++)
        {
            FzfRuneRange line = visible.Lines[index];
            FzfRowWriter writer = new(frame, row.FrameRowOf(row.Line + LineOf(index, count)), row.Area.Left, row.Area.Columns);
            WriteSigns(writer, row, look.Label, visible.MarkerAt(index, settings));

            // The line feed of the last line drawn is shown, as fzf does when it cuts a result off there.
            bool endsHere = index < count - 1 && FzfItemLines.EndsInLineFeed(runes, line);
            Rune[] text = runes[line.Start..(endsHere ? line.End - 1 : line.End)];
            PaintLine(writer, row, look, new FzfItemLine(text, FzfItemStretches.Within(stretches, line), split.Within(line), isContinued, row.Item.FillAt(line.End)));
            isContinued = !endsHere;
        }

        return count;
    }

    private void PaintLine(FzfRowWriter writer, FzfListRow row, FzfRowLook look, FzfItemLine line)
    {
        int columns = row.Area.Columns - row.View.ScrollbarColumns;
        int width = columns - settings.SignColumns;
        width = line.IsContinued ? WriteWrapSign(writer, width, look.WrapSign) : width;
        IReadOnlyList<FzfColourOffset> stretches = FzfItemStretches.WithDimLineBreaks(line.Stretches, line.Text, look.Text);
        FzfLineFitter fitter = new(settings, row.Item.MatchPositions is not null);
        foreach (FzfLinePart part in fitter.Fit(FzfItemLines.Shown(line.Text), stretches, line.Split, width))
        {
            FzfColouredTextWriter.Write(writer, part.Text, look.Text, settings.List.Tabstop, part.TabColumn);
        }

        writer.Fill(columns, line.Fill ?? look.Highlight ?? FzfRowStyles.Plain(row.Styles));
    }

    /// <summary>Where a line lies among the result's: lines grow upwards in the default layout, but a result still reads downwards.</summary>
    private int LineOf(int index, int count) => settings.List.Layout == FzfLayout.Default ? count - 1 - index : index;

    private void WriteSigns(FzfRowWriter writer, FzfListRow row, string label, string marker)
    {
        FzfStyles styles = row.Styles;
        if (label.Length == 0)
        {
            FzfGutter.Write(writer, settings, styles, row.IsCurrent, row.Index % 2 == 1);
        }
        else
        {
            writer.Write(label, row.IsCurrent ? styles.CurrentPointer : styles.Pointer);
        }

        if (row.Item.IsSelected)
        {
            writer.Write(marker, row.IsCurrent ? styles.CurrentMarker : styles.Marker);
        }
        else
        {
            writer.Write(settings.List.MarkerBlank, row.IsCurrent ? styles.CurrentMarkerBlank : FzfRowStyles.Plain(styles));
        }
    }

    /// <summary>Writes the wrap sign and gives the columns left after it: none when it had to be cut.</summary>
    private int WriteWrapSign(FzfRowWriter writer, int columns, CellStyle style)
    {
        if (columns < settings.WrapSignWidth)
        {
            writer.Write(string.Concat(FzfRowText.Truncate(settings.WrapSign, columns).Runes), style);
            return 0;
        }

        writer.Write(settings.WrapSign, style);
        return columns - settings.WrapSignWidth;
    }
}
