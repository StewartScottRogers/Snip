using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Render.Sections;

/// <summary>Text with colour codes as drawable lines, as fzf 0.76.0's <c>extractColor</c> reads headers, footers, prompts and labels: whether or not <c>--ansi</c> is given.</summary>
internal static class FzfAnsiLines
{
    /// <summary>The first line of <paramref name="text"/> (<c>firstLine</c>), its colour codes taken out.</summary>
    public static FzfListItem FirstLine(string text) => FzfListItem.FromAnsi(text.Split('\n', 2)[0]);

    /// <summary>Each line with its colour codes taken out, a colour left on at the end of one line carrying on into the next.</summary>
    public static IReadOnlyList<FzfListItem> Of(IEnumerable<string> lines)
    {
        List<FzfListItem> items = [];
        CellStyle style = CellStyle.Default;
        foreach (string line in lines)
        {
            // The line feed is drawn by no line: it is there to carry the style the line ends in.
            IReadOnlyList<StyledRun> runs = SgrParser.Parse(line + "\n", style);
            style = runs.Count > 0 ? runs[^1].Style : style;
            items.Add(ItemOf(runs));
        }

        return items;
    }

    private static FzfListItem ItemOf(IReadOnlyList<StyledRun> runs)
    {
        List<FzfColourSpan> colours = [];
        int start = 0;
        foreach (StyledRun run in runs)
        {
            int end = start + run.Text.TrimEnd('\n').EnumerateRunes().Count();
            if (run.Style != CellStyle.Default && end > start)
            {
                colours.Add(new FzfColourSpan(new FzfRuneRange(start, end), run.Style));
            }

            start = end;
        }

        return new FzfListItem(string.Concat(runs.Select(run => run.Text)).TrimEnd('\n')) { Colours = colours };
    }
}
