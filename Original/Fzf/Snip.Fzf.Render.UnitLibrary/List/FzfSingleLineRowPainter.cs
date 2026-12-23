using System.Text;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

/// <summary>
/// Draws a result on one line, as fzf 0.76.0's <c>printItem</c> and <c>printHighlighted</c> do without <c>--wrap</c>,
/// <c>--freeze-left</c>/<c>--freeze-right</c> or multi-line items (<c>src/terminal.go</c>, MIT): the pointer or gutter,
/// the marker or its blank, the text with its match, <c>--nth</c> fields and <c>--ansi</c> colours, cut to fit, and the
/// rest of the line filled, in the line's colours under <c>--highlight-line</c> or in the background of its <c>ESC[K</c>.
/// </summary>
internal sealed class FzfSingleLineRowPainter : IFzfListRowPainter
{
    /// <inheritdoc/>
    public bool Paints(FzfListRow row) => true;

    /// <inheritdoc/>
    public int Paint(ScreenFrame frame, FzfListRow row)
    {
        FzfListSettings settings = row.Settings;
        int columns = row.Area.Columns - row.View.ScrollbarColumns;
        FzfRowWriter writer = new(frame, row.FrameRowOf(row.Line), row.Area.Left, columns);
        WriteSigns(writer, row);
        int indent = settings.PointerWidth + settings.MarkerWidth;
        int maxWidth = columns - indent;
        if (maxWidth > 0)
        {
            WriteText(writer, row, maxWidth);
        }

        writer.Fill(columns, row.Item.FillAt(row.Item.Text.EnumerateRunes().Count()) ?? FzfRowStyles.HighlightOf(row) ?? FzfRowStyles.Plain(row.Styles));
        return 1;
    }

    private static void WriteSigns(FzfRowWriter writer, FzfListRow row)
    {
        FzfListSettings settings = row.Settings;
        if (row.IsCurrent && settings.Pointer.Length > 0)
        {
            writer.Write(settings.Pointer, row.Styles.CurrentPointer);
        }
        else
        {
            writer.Write(settings.PointerBlank, GutterStyle(row));
        }

        writer.Write(row.Item.IsSelected ? settings.Marker : settings.MarkerBlank, MarkerStyle(row));
    }

    /// <summary>The marker column's style: the marker's on a selected line, the blank's otherwise, each in the current line's colours there.</summary>
    private static CellStyle MarkerStyle(FzfListRow row)
    {
        FzfStyles styles = row.Styles;
        if (row.IsCurrent)
        {
            return row.Item.IsSelected ? styles.CurrentMarker : styles.CurrentMarkerBlank;
        }

        return row.Item.IsSelected ? styles.Marker : FzfRowStyles.Plain(styles);
    }

    /// <summary><c>gutter</c>: the current line's pointer blank, or every other line's gutter in its alternate colours.</summary>
    private static CellStyle GutterStyle(FzfListRow row)
    {
        FzfStyles styles = row.Styles;
        bool odd = row.Index % 2 == 1;
        if (row.IsCurrent)
        {
            return styles.CurrentPointerBlank;
        }

        if (row.Settings.IsGutterReversed)
        {
            return odd ? styles.AltPointerBlank : styles.PointerBlank;
        }

        return odd ? styles.AltGutter : styles.Gutter;
    }

    private static void WriteText(FzfRowWriter writer, FzfListRow row, int maxWidth)
    {
        FzfListItem item = row.Item;
        FzfRowPalette palette = FzfRowStyles.PaletteOf(row);
        Rune[] runes = [.. item.Text.EnumerateRunes()];
        IReadOnlyList<FzfRuneRange> nthRanges = palette.StylesNth ? [.. item.NthRanges.Order(RangeOrder.Instance)] : [];
        IReadOnlyList<FzfColourOffset> offsets = FzfRowColours.Of(item, MatchRanges(runes, item.MatchPositions), nthRanges, palette);
        FzfFittedText fitted = FzfHorizontalScroll.Fit(runes, offsets, item.MatchPositions is not null, maxWidth, row.Settings);
        WriteColoured(writer, fitted, palette.Base, row.Settings.Tabstop);
    }

    /// <summary>Each matched position as the whole grapheme that starts there, sorted, as <c>printHighlighted</c> makes them.</summary>
    private static List<FzfRuneRange> MatchRanges(Rune[] runes, IReadOnlyList<int>? positions)
    {
        List<FzfRuneRange> ranges = [];
        foreach (int position in positions ?? [])
        {
            int length = FzfRowText.GraphemesOf(runes[position..]).Select(grapheme => grapheme.Runes).FirstOrDefault(1);
            ranges.Add(new FzfRuneRange(position, position + length));
        }

        ranges.Sort(RangeOrder.Instance);
        return ranges;
    }

    /// <summary><c>printColoredString</c>: the text in the base style, each styled stretch in its own, tabs expanded.</summary>
    internal static void WriteColoured(FzfRowWriter writer, FzfFittedText fitted, CellStyle baseStyle, int tabstop)
    {
        Rune[] text = fitted.Runes;
        int index = 0;
        int column = 0;
        foreach (FzfColourOffset offset in fitted.Offsets)
        {
            int begin = Math.Clamp(offset.Start, index, text.Length);
            int end = Math.Clamp(offset.End, index, text.Length);
            column = WriteTabbed(writer, text[index..begin], baseStyle, column, tabstop);
            column = WriteTabbed(writer, text[begin..end], offset.Style, column, tabstop);
            index = end;
        }

        WriteTabbed(writer, text[index..], baseStyle, column, tabstop);
    }

    /// <summary><c>processTabs</c> and print: each grapheme in turn, a tab as spaces to the next tab stop.</summary>
    private static int WriteTabbed(FzfRowWriter writer, Rune[] runes, CellStyle style, int column, int tabstop)
    {
        foreach ((string grapheme, _) in FzfRowText.GraphemesOf(runes))
        {
            int width = FzfRowText.WidthAt(grapheme, column, tabstop);
            if (grapheme == "\t")
            {
                writer.Write(new string(' ', width), style);
            }
            else
            {
                writer.WriteGrapheme(grapheme, width, style);
            }

            column += width;
        }

        return column;
    }

    /// <summary>fzf's <c>compareOffsets</c>: by start, then by end.</summary>
    private sealed class RangeOrder : IComparer<FzfRuneRange>
    {
        public static RangeOrder Instance { get; } = new();

        public int Compare(FzfRuneRange x, FzfRuneRange y) => x.Start != y.Start ? x.Start.CompareTo(y.Start) : x.End.CompareTo(y.End);
    }
}
