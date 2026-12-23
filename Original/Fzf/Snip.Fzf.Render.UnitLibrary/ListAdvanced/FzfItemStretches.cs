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
        IEnumerable<int> positions = (item.MatchPositions ?? []).Where(position => position < runes.Length);
        return FzfRowColours.Of(item, Sorted(positions.Select(position => GraphemeAt(runes, position))), nthRanges, palette);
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
        int[] breaks = [.. Enumerable.Range(0, line.Length).Where(index => FzfItemLines.IsLineBreak(line[index]))];
        if (breaks.Length == 0)
        {
            return stretches;
        }

        List<FzfColourOffset> cut = [];
        int drawn = 0;
        int next = 0;
        foreach (FzfColourOffset stretch in stretches)
        {
            // Matched characters of one grapheme overlap; the first stretch over a rune draws it.
            int start = Math.Max(stretch.Start, drawn);
            next = AddDimmed(cut, breaks, next, new FzfColourOffset(drawn, start, baseStyle, false), false);
            next = AddDimmed(cut, breaks, next, stretch with { Start = start }, true);
            drawn = Math.Max(drawn, stretch.End);
        }

        AddDimmed(cut, breaks, next, new FzfColourOffset(drawn, line.Length, baseStyle, false), false);
        return cut;
    }

    /// <summary>
    /// Adds the line breaks in <paramref name="stretch"/> dimmed, and with <paramref name="addsText"/> its text around
    /// them; <paramref name="next"/> is the first break not added yet, and the result the first one after the stretch.
    /// </summary>
    private static int AddDimmed(List<FzfColourOffset> cut, int[] breaks, int next, FzfColourOffset stretch, bool addsText)
    {
        CellStyle dimmed = stretch.Style with { Attributes = stretch.Style.Attributes | CellAttributes.Dim };
        int start = stretch.Start;
        for (; next < breaks.Length && breaks[next] < stretch.End; next++)
        {
            AddText(cut, stretch with { Start = start, End = breaks[next] }, addsText);
            cut.Add(new FzfColourOffset(breaks[next], breaks[next] + 1, dimmed, stretch.IsMatch));
            start = breaks[next] + 1;
        }

        AddText(cut, stretch with { Start = start }, addsText);
        return next;
    }

    private static void AddText(List<FzfColourOffset> cut, FzfColourOffset text, bool addsText)
    {
        if (addsText && text.End > text.Start)
        {
            cut.Add(text);
        }
    }

    private static FzfRuneRange GraphemeAt(Rune[] runes, int position) =>
        new(position, position + FzfRowText.GraphemesOf(runes[position..]).Select(grapheme => grapheme.Runes).FirstOrDefault(1));

    private static List<FzfRuneRange> Sorted(IEnumerable<FzfRuneRange> ranges) => [.. ranges.OrderBy(range => range.Start).ThenBy(range => range.End)];
}
