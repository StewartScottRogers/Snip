using System.Text;
using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>The styled stretches of a result's text, whole and line by line, as fzf 0.76.0's <c>printHighlighted</c> makes them (<c>src/terminal.go</c>, MIT).</summary>
internal static class FzfItemStretches
{
    /// <summary>The stretches of the whole text: its match, its <c>--nth</c> fields and its <c>--ansi</c> colours.</summary>
    public static IReadOnlyList<FzfColourOffset> Of(FzfListItem item, Rune[] runes, FzfRowPalette palette)
    {
        IReadOnlyList<FzfRuneRange> nthRanges = palette.StylesNth ? Sorted(item.NthRanges) : [];
        return FzfRowColours.Of(item, Sorted((item.MatchPositions ?? []).Select(position => GraphemeAt(runes, position))), nthRanges, palette);
    }

    /// <summary>
    /// The stretches in <paramref name="line"/>, counted from its start. One that reaches the line's end keeps the whole
    /// text's index there, as in fzf, so a match that wraps on or ends the line counts as running past it.
    /// </summary>
    public static IReadOnlyList<FzfColourOffset> Within(IReadOnlyList<FzfColourOffset> stretches, FzfRuneRange line) =>
    [
        .. stretches
            .Where(stretch => stretch.Start < line.End && stretch.End > line.Start)
            .Select(stretch => stretch with
            {
                Start = Math.Max(stretch.Start, line.Start) - line.Start,
                End = stretch.End < line.End ? stretch.End - line.Start : line.End,
            }),
    ];

    /// <summary>The stretches with every line feed and carriage return of <paramref name="line"/> dimmed, as fzf's renderer draws their signs.</summary>
    /// <param name="stretches">The line's stretches.</param>
    /// <param name="line">The line's text.</param>
    /// <param name="baseStyle">The style of the text outside the stretches.</param>
    /// <returns>The stretches, cut around each dimmed sign.</returns>
    public static IReadOnlyList<FzfColourOffset> WithDimLineBreaks(IReadOnlyList<FzfColourOffset> stretches, Rune[] line, CellStyle baseStyle)
    {
        for (int index = 0; index < line.Length; index++)
        {
            if (FzfItemLines.IsLineBreak(line[index]))
            {
                stretches = WithDimRune(stretches, index, baseStyle);
            }
        }

        return stretches;
    }

    private static List<FzfColourOffset> WithDimRune(IReadOnlyList<FzfColourOffset> stretches, int index, CellStyle baseStyle)
    {
        List<FzfColourOffset> before = [.. stretches.Where(stretch => stretch.Start < index).Select(stretch => stretch with { End = Math.Min(stretch.End, index) })];
        List<FzfColourOffset> after = [.. stretches.Where(stretch => stretch.End > index + 1).Select(stretch => stretch with { Start = Math.Max(stretch.Start, index + 1) })];
        FzfColourOffset covering = stretches
            .Where(stretch => stretch.Start <= index && stretch.End > index)
            .DefaultIfEmpty(new FzfColourOffset(index, index + 1, baseStyle, false))
            .First();
        CellStyle dimmed = covering.Style with { Attributes = covering.Style.Attributes | CellAttributes.Dim };
        return [.. before, new FzfColourOffset(index, index + 1, dimmed, covering.IsMatch), .. after];
    }

    private static FzfRuneRange GraphemeAt(Rune[] runes, int position) =>
        new(position, position + FzfRowText.GraphemesOf(runes[position..]).Select(grapheme => grapheme.Runes).FirstOrDefault(1));

    private static List<FzfRuneRange> Sorted(IEnumerable<FzfRuneRange> ranges) => [.. ranges.OrderBy(range => range.Start).ThenBy(range => range.End)];
}
