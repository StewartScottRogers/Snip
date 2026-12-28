using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Options.Typed.Theme;

namespace Snip.Fzf.Options;

/// <summary>
/// fzf 0.76.0's checks that combine several options, made once every option is read (its <c>validateOptions</c>),
/// so a later option can undo what an earlier one did wrong.
/// </summary>
internal static class FzfCombinedOptionChecks
{
    private const string InlineUnsupported = "inline border is only supported for --header-border, --header-lines-border, and --footer-border";

    /// <summary>Makes the checks in fzf's order and gives the options back unchanged, or fails with fzf's message.</summary>
    public static FzfOptions Check(FzfOptions options)
    {
        FzfSignChecks.Check(options);
        CheckAdaptiveHeight(options);
        CheckNthColor(options);
        CheckInlineBorders(options);
        return options;
    }

    /// <summary>
    /// An adaptive <c>--height=~N</c> takes no top or bottom percent margin or padding, unless a popup asked for
    /// after it replaces the height.
    /// </summary>
    private static void CheckAdaptiveHeight(FzfOptions options)
    {
        FzfSizes sizes = FzfSizes.From(options);
        if (sizes.Height is not { Adaptive: true } || IsPopupAfterHeight(options, sizes))
        {
            return;
        }

        CheckNoVerticalPercent(sizes.Margin, "margin");
        CheckNoVerticalPercent(sizes.Padding, "padding");
    }

    private static bool IsPopupAfterHeight(FzfOptions options, FzfSizes sizes) =>
        sizes.Popup is not null
        && options.InteractiveOrder.FindLastIndex(option => option.Key is "tmux" or "popup")
            > options.InteractiveOrder.FindLastIndex(option => option.Key == "height");

    private static void CheckNoVerticalPercent(FzfSides sides, string name)
    {
        if (sides.Top.IsPercent || sides.Bottom.IsPercent)
        {
            throw new FzfOptionsException($"adaptive height is not compatible with top/bottom percent {name}");
        }
    }

    /// <summary>The <c>nth</c> element of the theme takes attributes only, no colour.</summary>
    private static void CheckNthColor(FzfOptions options)
    {
        // NO_COLOR gives nth no colour either way, so the environment need not be read here.
        if (FzfTheme.From(options, _ => null).Theme[FzfThemeElement.Nth].Color.IsDefined)
        {
            throw new FzfOptionsException("only ANSI attributes are allowed for 'nth' (regular, bold, underline, reverse, dim, italic, strikethrough)");
        }
    }

    private static void CheckInlineBorders(FzfOptions options)
    {
        // No platform's default style is inline, so either default gives the same answers here.
        FzfBorderStyles borders = FzfBorderStyles.From(options, FzfBorderStyles.UnixDefault);
        FzfBorderStyle preview = FzfPreviewWindowSpec.From(options, FzfBorderStyles.UnixDefault).Border;
        if (new[] { borders.Border, borders.List, borders.Input, preview }.Contains(FzfBorderStyle.Inline))
        {
            throw new FzfOptionsException(InlineUnsupported);
        }

        if (borders.Header == FzfBorderStyle.Inline && !AllowsInlineHeader(borders.HeaderLines))
        {
            throw new FzfOptionsException("--header-border=inline requires --header-lines-border to be inline or unset");
        }
    }

    private static bool AllowsInlineHeader(FzfBorderStyle headerLines) =>
        headerLines is FzfBorderStyle.Inline or FzfBorderStyle.Undefined or FzfBorderStyle.None;
}
