using System.Text;
using Snip.Fzf.Render.List;
using static Snip.Fzf.Render.List.FzfRowText;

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
    private readonly int tabstop = settings.List.Tabstop;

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
        (Rune[] ellipsis, int ellipsisWidth) = Truncate(settings.List.Ellipsis, columns);

        // A frozen part leaves columns for the ellipsis of the middle.
        int limit = side == Side.Middle ? columns : columns - ellipsisWidth;
        int width = Measure(whole.Runes, tabColumn, tabstop, limit).Width;
        if (settings.Wrap || width <= limit)
        {
            return whole with { Width = width };
        }

        FzfFittedText cut = Cut(whole, side, matchEnd, columns, ellipsis, ellipsisWidth);
        return cut with { Width = WidthWithLimit(cut.Runes, tabstop, columns) };
    }

    private FzfFittedText Cut(FzfFittedText whole, Side side, int matchEnd, int columns, Rune[] ellipsis, int ellipsisWidth)
    {
        if (!settings.List.HorizontalScroll || side == Side.Left)
        {
            return CutRight(whole, columns, ellipsis, ellipsisWidth);
        }

        if (side == Side.Right || (settings.List.KeepRight && !hasMatchPositions))
        {
            return CutLeft(whole, columns, ellipsis, ellipsisWidth);
        }

        return Scroll(whole, matchEnd, columns, ellipsis, ellipsisWidth);
    }

    private FzfFittedText Scroll(FzfFittedText whole, int matchEnd, int columns, Rune[] ellipsis, int ellipsisWidth)
    {
        Rune[] runes = whole.Runes;
        int shown = Math.Clamp(matchEnd + Math.Min((columns / 2) - ellipsisWidth, settings.List.HorizontalScrollOffset), 0, runes.Length);
        if (!Overflows(runes[..shown], tabstop, columns - ellipsisWidth))
        {
            return CutRight(whole, columns, ellipsis, ellipsisWidth);
        }

        bool cutsRight = Overflows(runes[shown..], tabstop, ellipsisWidth);
        return CutLeft(cutsRight ? whole with { Runes = [.. runes[..shown], .. ellipsis] } : whole, columns, ellipsis, ellipsisWidth);
    }

    private FzfFittedText CutRight(FzfFittedText whole, int columns, Rune[] ellipsis, int ellipsisWidth)
    {
        // Tab stops counted from the part's own start can make the text fit after all; the ellipsis is drawn all the same.
        int overflow = Measure(whole.Runes, 0, tabstop, columns - ellipsisWidth).OverflowIndex;
        Rune[] kept = overflow < 0 ? whole.Runes : whole.Runes[..overflow];
        return whole with { Runes = [.. kept, .. ellipsis] };
    }

    private FzfFittedText CutLeft(FzfFittedText whole, int columns, Rune[] ellipsis, int ellipsisWidth)
    {
        (Rune[] kept, int trimmed) = FzfLeftTrim.Trim(whole.Runes, columns, ellipsisWidth, tabstop);
        int shift = trimmed - ellipsis.Length;
        return whole with { Runes = [.. ellipsis, .. kept], Offsets = [.. whole.Offsets.Select(offset => offset.ShiftedLeft(shift))] };
    }
}
