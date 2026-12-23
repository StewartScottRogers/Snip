using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Render.List.FzfStyleMerge;

namespace Snip.Fzf.Render.List;

/// <summary>
/// fzf 0.76.0's <c>Result.colorOffsets</c> (<c>src/result.go</c>, MIT): the styled stretches of a line from its match, its
/// <c>--nth</c> fields and its <c>--ansi</c> colours, a new stretch wherever any of the three changes. The match is drawn
/// over the colours; a colour's unset foreground or background shows the line's own.
/// </summary>
internal static class FzfRowColours
{
    /// <summary>The line's styled stretches, in order.</summary>
    /// <param name="item">The line, with its colours.</param>
    /// <param name="matches">The matched stretches, sorted.</param>
    /// <param name="nthRanges">The <c>--nth</c> stretches to style, sorted; empty when they are not styled apart.</param>
    /// <param name="palette">The line's styles.</param>
    /// <returns>The stretches; text in none of them is drawn in the base style.</returns>
    public static IReadOnlyList<FzfColourOffset> Of(FzfListItem item, IReadOnlyList<FzfRuneRange> matches, IReadOnlyList<FzfRuneRange> nthRanges, FzfRowPalette palette)
    {
        if (item.Colours.Count == 0 && nthRanges.Count == 0)
        {
            return [.. matches.Select(match => new FzfColourOffset(match.Start, match.End, palette.Match, true))];
        }

        Cell[] cells = CellsOf(item.Colours, matches, nthRanges);
        List<FzfColourOffset> offsets = [];
        Cell current = default;
        int start = 0;
        for (int index = 0; index < cells.Length; index++)
        {
            if (cells[index] != current)
            {
                AddStretch(offsets, start, index, current, palette);
                start = index;
                current = cells[index];
            }
        }

        return offsets;
    }

    private static Cell[] CellsOf(IReadOnlyList<FzfColourSpan> colours, IReadOnlyList<FzfRuneRange> matches, IReadOnlyList<FzfRuneRange> nthRanges)
    {
        Cell[] cells = new Cell[EndOf(colours, matches, nthRanges) + 1];
        foreach (FzfColourSpan colour in colours)
        {
            Fill(cells, colour.Range, _ => new Cell(colour.Style, false, false));
        }

        Mark(cells, matches, cell => cell with { IsMatch = true });
        Mark(cells, nthRanges, cell => cell with { IsNth = true });
        return cells;
    }

    private static int EndOf(IReadOnlyList<FzfColourSpan> colours, IReadOnlyList<FzfRuneRange> matches, IReadOnlyList<FzfRuneRange> nthRanges) =>
        colours.Select(colour => colour.Range).Concat(matches).Concat(nthRanges).Max(range => range.End);

    private static void Mark(Cell[] cells, IReadOnlyList<FzfRuneRange> ranges, Func<Cell, Cell> change)
    {
        foreach (FzfRuneRange range in ranges)
        {
            Fill(cells, range, change);
        }
    }

    private static void Fill(Cell[] cells, FzfRuneRange range, Func<Cell, Cell> change)
    {
        for (int index = range.Start; index < range.End; index++)
        {
            cells[index] = change(cells[index]);
        }
    }

    /// <summary>
    /// <c>add</c>: the stretch the runes from <paramref name="start"/> to <paramref name="end"/> make, unless nothing covers
    /// them; a stretch always holds at least one rune, since a new one starts only where the cover changes.
    /// </summary>
    private static void AddStretch(List<FzfColourOffset> offsets, int start, int end, Cell cell, FzfRowPalette palette)
    {
        if (cell == default)
        {
            return;
        }

        CellStyle style = cell.IsMatch ? MatchStyle(cell, palette) : OtherStyle(cell, palette);
        offsets.Add(new FzfColourOffset(start, end, style, cell.IsMatch));
    }

    private static CellStyle MatchStyle(Cell cell, FzfRowPalette palette)
    {
        CellStyle style = Merge(cell.IsNth ? palette.NthBase : palette.Base, palette.Match);
        return cell.Colour is CellStyle ansi ? MatchOverColour(cell, ansi, style, palette) : style;
    }

    /// <summary>
    /// A match over coloured text: the match's colours over the text's, unless the match sets no foreground and the text
    /// shows a background, when the text keeps its own colours.
    /// </summary>
    private static CellStyle MatchOverColour(Cell cell, CellStyle ansi, CellStyle match, FzfRowPalette palette)
    {
        CellStyle original = WithColour(ansi, palette.Match, palette.Stripped.Match, palette);
        if (match.Foreground != TerminalColour.Default || !HasBackground(original))
        {
            return MergeNonDefault(original, match);
        }

        return cell.IsNth ? original with { Attributes = Merge(original.Attributes, palette.NthOverColours) } : original;
    }

    private static CellStyle OtherStyle(Cell cell, FzfRowPalette palette)
    {
        (CellStyle style, CellStyle? stripped) = cell.IsNth ? (palette.NthBase, palette.Stripped.Nth) : (palette.Base, palette.Stripped.Text);
        return cell.Colour is CellStyle ansi ? WithColour(ansi, style, stripped, palette) : style;
    }

    /// <summary>
    /// <c>ansiToColorPair</c>: the colour's foreground and background, the line's own where it sets none, with
    /// <paramref name="under"/>'s attributes added; without colours, only the colour's attributes over <paramref name="under"/>.
    /// Where the theme strips colours, <paramref name="stripped"/> takes the place of all of it.
    /// </summary>
    private static CellStyle WithColour(CellStyle ansi, CellStyle under, CellStyle? stripped, FzfRowPalette palette)
    {
        CellAttributes attributes = ansi.Attributes | under.Attributes;
        if (!palette.Colored)
        {
            return under with { Attributes = attributes };
        }

        if (stripped is CellStyle style)
        {
            return style;
        }

        return new CellStyle(
            ansi.Foreground == TerminalColour.Default ? palette.Base.Foreground : ansi.Foreground,
            ansi.Background == TerminalColour.Default ? palette.Base.Background : ansi.Background,
            attributes);
    }

    /// <summary>What covers one rune: its colour, if any, and whether it is matched and in an <c>--nth</c> field.</summary>
    private readonly record struct Cell(CellStyle? Colour, bool IsMatch, bool IsNth);
}
