using System.Text;
using static Snip.Fzf.Render.List.FzfRowText;

namespace Snip.Fzf.Render.List;

/// <summary>
/// How fzf 0.76.0 fits a long line in its columns (<c>printHighlighted</c> in <c>src/terminal.go</c>, MIT). Without
/// <c>--hscroll</c>, or when the match ends early enough, the right end is cut behind an ellipsis; otherwise the left end
/// is cut so the match shows with <c>--hscroll-off</c> columns after it, and the right end too when the text runs on past
/// that. <c>--keep-right</c> shows the right end of a line that has no match positions.
/// </summary>
internal static class FzfHorizontalScroll
{
    /// <summary>Fits <paramref name="runes"/> in <paramref name="maxWidth"/> columns.</summary>
    /// <param name="runes">The line's text.</param>
    /// <param name="offsets">Its styled stretches.</param>
    /// <param name="hasMatchPositions">Whether the query gave match positions (fzf's <c>pos != nil</c>).</param>
    /// <param name="maxWidth">The columns the text has, more than 0.</param>
    /// <param name="settings">The list options.</param>
    /// <returns>The text to draw.</returns>
    public static FzfFittedText Fit(Rune[] runes, IReadOnlyList<FzfColourOffset> offsets, bool hasMatchPositions, int maxWidth, FzfListSettings settings)
    {
        int tabstop = settings.Tabstop;
        int width = WidthWithLimit(runes, tabstop, maxWidth);
        if (width <= maxWidth)
        {
            return new FzfFittedText(runes, offsets, width);
        }

        (Rune[] ellipsis, int ellipsisWidth) = Truncate(settings.Ellipsis, maxWidth);
        FzfFittedText cut;
        if (!settings.HorizontalScroll)
        {
            cut = new FzfFittedText([.. TrimRight(runes, tabstop, maxWidth - ellipsisWidth), .. ellipsis], offsets, 0);
        }
        else if (settings.KeepRight && !hasMatchPositions)
        {
            cut = CutLeft(runes, offsets, maxWidth, ellipsis, ellipsisWidth, tabstop);
        }
        else
        {
            cut = Scroll(runes, offsets, maxWidth, ellipsis, ellipsisWidth, settings);
        }

        return cut with { Width = WidthWithLimit(cut.Runes, tabstop, maxWidth) };
    }

    private static FzfFittedText Scroll(Rune[] runes, IReadOnlyList<FzfColourOffset> offsets, int maxWidth, Rune[] ellipsis, int ellipsisWidth, FzfListSettings settings)
    {
        int tabstop = settings.Tabstop;
        int matchEnd = offsets.Where(offset => offset.IsMatch).Select(offset => offset.End).DefaultIfEmpty(0).Max();
        int shown = Math.Clamp(matchEnd + Math.Min((maxWidth / 2) - ellipsisWidth, settings.HorizontalScrollOffset), 0, runes.Length);
        if (!Overflows(runes[..shown], tabstop, maxWidth - ellipsisWidth))
        {
            return new FzfFittedText([.. TrimRight(runes, tabstop, maxWidth - ellipsisWidth), .. ellipsis], offsets, 0);
        }

        if (Overflows(runes[shown..], tabstop, ellipsisWidth))
        {
            runes = [.. runes[..shown], .. ellipsis];
        }

        return CutLeft(runes, offsets, maxWidth, ellipsis, ellipsisWidth, tabstop);
    }

    private static FzfFittedText CutLeft(Rune[] runes, IReadOnlyList<FzfColourOffset> offsets, int maxWidth, Rune[] ellipsis, int ellipsisWidth, int tabstop)
    {
        (Rune[] kept, int trimmed) = FzfLeftTrim.Trim(runes, maxWidth, ellipsisWidth, tabstop);
        int shift = trimmed - ellipsis.Length;
        return new FzfFittedText([.. ellipsis, .. kept], [.. offsets.Select(offset => offset.ShiftedLeft(shift))], 0);
    }
}
