using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Render.List;

/// <summary>One result as the list draws it: its shown text, its <c>--ansi</c> colours, where the query matched it and whether it is marked.</summary>
/// <param name="Text">The shown text, without colour codes; tabs are expanded when drawn.</param>
public sealed record FzfListItem(string Text)
{
    /// <summary>The stretches of the text its colour codes styled, in order.</summary>
    public IReadOnlyList<FzfColourSpan> Colours { get; init; } = [];

    /// <summary>
    /// The matched runes' indices, as the matcher gives them, or <see langword="null"/> when the query is empty (fzf's
    /// <c>pos == nil</c>, when <c>--keep-right</c> shows the line's right end).
    /// </summary>
    public IReadOnlyList<int>? MatchPositions { get; init; }

    /// <summary>The <c>--nth</c> fields' text without their trailing white space, which the <c>nth</c> colour styles.</summary>
    public IReadOnlyList<FzfRuneRange> NthRanges { get; init; } = [];

    /// <summary>Whether the result is marked (<c>--multi</c>).</summary>
    public bool IsSelected { get; init; }

    /// <summary>A result from text carrying colour codes, as <c>--ansi</c> shows it: the codes removed and kept as <see cref="Colours"/>.</summary>
    /// <param name="coloredText">The text with its SGR codes.</param>
    /// <returns>The item; a stretch in the default style is not a colour.</returns>
    public static FzfListItem FromAnsi(string coloredText)
    {
        IReadOnlyList<StyledRun> runs = SgrParser.Parse(coloredText);
        List<FzfColourSpan> colours = [];
        int start = 0;
        foreach (StyledRun run in runs)
        {
            int end = start + run.Text.EnumerateRunes().Count();
            if (run.Style != CellStyle.Default)
            {
                colours.Add(new FzfColourSpan(new FzfRuneRange(start, end), run.Style));
            }

            start = end;
        }

        return new FzfListItem(string.Concat(runs.Select(run => run.Text))) { Colours = colours };
    }
}
