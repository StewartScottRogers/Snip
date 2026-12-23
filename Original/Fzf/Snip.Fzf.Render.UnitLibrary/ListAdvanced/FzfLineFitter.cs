using System.Text;
using Snip.Fzf.Render.List;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>
/// Fits one line in its columns as fzf 0.76.0's <c>printHighlighted</c> does (<c>src/terminal.go</c>, MIT): the frozen left
/// part first, cut at its right end; then the frozen right part, cut at its left end; then the middle in the columns left,
/// scrolled to show the match. A wrapped line is never cut.
/// </summary>
/// <param name="settings">The list options.</param>
/// <param name="hasMatchPositions">Whether the query gave match positions (fzf's <c>pos != nil</c>).</param>
internal sealed class FzfLineFitter(FzfAdvancedListSettings settings, bool hasMatchPositions)
{
    /// <summary>Which part of a line is fitted.</summary>
    private enum Side
    {
        Left,
        Right,
        Middle,
    }

    /// <summary>The parts of <paramref name="line"/> to draw, from left to right.</summary>
    /// <param name="line">The line's text.</param>
    /// <param name="offsets">Its styled stretches.</param>
    /// <param name="split">Where its frozen parts are.</param>
    /// <param name="columns">The columns there are.</param>
    /// <returns>The parts; those without columns left are not drawn.</returns>
    public IReadOnlyList<FzfLinePart> Fit(Rune[] line, IReadOnlyList<FzfColourOffset> offsets, FzfFreezeSplit split, int columns)
    {
        int leftEnd = split.LeftEnd;
        int rightStart = split.RightStart >= leftEnd ? split.RightStart : line.Length;
        int left = columns;
        FzfLinePart? leftPart = FitPart(line, offsets, new FzfRuneRange(0, leftEnd), Side.Left, 0, ref left);
        FzfLinePart? rightPart = FitPart(line, offsets, new FzfRuneRange(rightStart, line.Length), Side.Right, 0, ref left);
        FzfLinePart? middlePart = FitPart(line, offsets, new FzfRuneRange(leftEnd, rightStart), Side.Middle, leftPart?.Text.Width ?? 0, ref left);
        return [.. new[] { leftPart, middlePart, rightPart }.OfType<FzfLinePart>()];
    }

    private FzfLinePart? FitPart(Rune[] line, IReadOnlyList<FzfColourOffset> offsets, FzfRuneRange part, Side side, int tabColumn, ref int columns)
    {
        if (part.Start == part.End || columns <= 0)
        {
            return null;
        }

        int matchEnd = offsets.Where(offset => offset.IsMatch).Select(offset => offset.End).DefaultIfEmpty(0).Max() - part.Start;
        FzfFittedText whole = new(line[part.Start..part.End], [.. offsets.Select(offset => offset.ShiftedLeft(part.Start))], 0);
        FzfFittedText fitted = FitText(whole, side, tabColumn, matchEnd, columns);
        columns -= fitted.Width;
        return new FzfLinePart(fitted, tabColumn);
    }

    private FzfFittedText FitText(FzfFittedText whole, Side side, int tabColumn, int matchEnd, int columns)
    {
        FzfHorizontalScroll scroll = new(settings.List, columns);

        // A frozen part leaves columns for the ellipsis of the middle.
        int limit = side == Side.Middle ? columns : columns - scroll.EllipsisWidth;
        int width = FzfRowText.Measure(whole.Runes, tabColumn, settings.List.Tabstop, limit).Width;
        if (settings.Wrap || width <= limit)
        {
            return whole with { Width = width };
        }

        return side switch
        {
            Side.Left => scroll.CutRight(whole),
            Side.Right => scroll.CutLeft(whole),
            _ => scroll.ScrollToMatch(whole, matchEnd, hasMatchPositions),
        };
    }
}
