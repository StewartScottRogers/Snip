using System.Text;
using static Snip.Fzf.Render.List.FzfRowText;

namespace Snip.Fzf.Render.List;

/// <summary>
/// How fzf 0.76.0 cuts text too long for its columns (<c>printHighlighted</c> in <c>src/terminal.go</c>, MIT). Without
/// <c>--hscroll</c>, or when the match ends early enough, the right end is cut behind an ellipsis; otherwise the left end
/// is cut so the match shows with <c>--hscroll-off</c> columns after it, and the right end too when the text runs on past
/// that. <c>--keep-right</c> shows the right end of a line that has no match positions.
/// </summary>
internal sealed class FzfHorizontalScroll
{
    private readonly FzfListSettings settings;
    private readonly int columns;
    private readonly Rune[] ellipsis;

    /// <summary>The cuts for text that has <paramref name="columns"/> columns, more than 0.</summary>
    /// <param name="settings">The list options.</param>
    /// <param name="columns">The columns.</param>
    public FzfHorizontalScroll(FzfListSettings settings, int columns)
    {
        this.settings = settings;
        this.columns = columns;
        (ellipsis, EllipsisWidth) = Truncate(settings.Ellipsis, columns);
    }

    /// <summary>The columns the ellipsis takes, itself cut when it is wider than the text's columns.</summary>
    public int EllipsisWidth { get; }

    /// <summary>Fits a line that has no match, such as the prompt or a header line; one that fits is left as it is.</summary>
    /// <param name="line">The line's text and its styled stretches.</param>
    /// <returns>The text to draw.</returns>
    public FzfFittedText FitUnmatched(FzfFittedText line)
    {
        int width = WidthWithLimit(line.Runes, settings.Tabstop, columns);
        return width <= columns ? line with { Width = width } : ScrollToMatch(line, 0, false);
    }

    /// <summary>Cuts <paramref name="text"/>, which is too long, at the end or ends the options and its match leave out of view.</summary>
    /// <param name="text">The text and its styled stretches.</param>
    /// <param name="matchEnd">The rune index after the match, 0 or less when the match does not reach the text.</param>
    /// <param name="hasMatchPositions">Whether the query gave match positions (fzf's <c>pos != nil</c>).</param>
    /// <returns>The text to draw.</returns>
    public FzfFittedText ScrollToMatch(FzfFittedText text, int matchEnd, bool hasMatchPositions)
    {
        if (!settings.HorizontalScroll)
        {
            return CutRight(text);
        }

        if (settings.KeepRight && !hasMatchPositions)
        {
            return CutLeft(text);
        }

        Rune[] runes = text.Runes;
        int shown = Math.Clamp(matchEnd + Math.Min((columns / 2) - EllipsisWidth, settings.HorizontalScrollOffset), 0, runes.Length);
        if (!Overflows(runes[..shown], settings.Tabstop, columns - EllipsisWidth))
        {
            return CutRight(text);
        }

        bool cutsRight = Overflows(runes[shown..], settings.Tabstop, EllipsisWidth);
        return CutLeft(cutsRight ? text with { Runes = [.. runes[..shown], .. ellipsis] } : text);
    }

    /// <summary>Cuts the right end behind the ellipsis.</summary>
    /// <param name="text">The text and its styled stretches.</param>
    /// <returns>The text to draw.</returns>
    /// <remarks>Tab stops counted from the text's own start can make it fit after all; the ellipsis is drawn all the same.</remarks>
    public FzfFittedText CutRight(FzfFittedText text) =>
        Measured(text with { Runes = [.. TrimRight(text.Runes, settings.Tabstop, columns - EllipsisWidth), .. ellipsis] });

    /// <summary>Cuts the left end behind the ellipsis.</summary>
    /// <param name="text">The text and its styled stretches.</param>
    /// <returns>The text to draw.</returns>
    public FzfFittedText CutLeft(FzfFittedText text)
    {
        (Rune[] kept, int trimmed) = FzfLeftTrim.Trim(text.Runes, columns, EllipsisWidth, settings.Tabstop);
        int shift = trimmed - ellipsis.Length;
        return Measured(new FzfFittedText([.. ellipsis, .. kept], [.. text.Offsets.Select(offset => offset.ShiftedLeft(shift))], 0));
    }

    private FzfFittedText Measured(FzfFittedText cut) => cut with { Width = WidthWithLimit(cut.Runes, settings.Tabstop, columns) };
}
