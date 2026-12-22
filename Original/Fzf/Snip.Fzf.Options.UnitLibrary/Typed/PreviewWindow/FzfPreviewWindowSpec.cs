using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Options.Typed.PreviewWindow;

/// <summary>
/// fzf 0.76.0's preview window layout, its <c>previewOpts</c> without the command, after every option that sets it:
/// each <c>--preview-window</c> layers onto the layout so far (its <c>default</c> keyword resets it),
/// <c>--preview-border</c> and <c>--no-preview-border</c> set the border, and <c>--style</c> sets the border and
/// whether the scroll position is shown.
/// </summary>
/// <param name="Position">Where the preview sits.</param>
/// <param name="Size">The preview's width (left, right) or height (up, down, next), a percentage of at most 99.</param>
/// <param name="Border">
/// The preview's border style; <c>border-line</c> gives <see cref="FzfBorderStyle.Line"/>, a line on the side
/// facing the list.
/// </param>
/// <param name="Hidden">Whether the preview starts hidden (<c>hidden</c>; <c>nohidden</c>).</param>
/// <param name="Wrap">Whether long lines wrap (<c>wrap</c>, <c>wrap-word</c>; <c>nowrap</c>).</param>
/// <param name="WrapWord">Whether lines wrap at word boundaries (<c>wrap-word</c>).</param>
/// <param name="Cycle">Whether scrolling past the end returns to the start (<c>cycle</c>; <c>nocycle</c>).</param>
/// <param name="Follow">Whether the preview follows the end of its output (<c>follow</c>; <c>nofollow</c>).</param>
/// <param name="Info">Whether the scroll position is shown (<c>info</c>; <c>noinfo</c>).</param>
/// <param name="HeaderLines">How many first lines stay fixed as a header (<c>~N</c>).</param>
/// <param name="Scroll">The initial scroll offset (<c>+SCROLL[OFFSETS][/DENOM]</c>), or <see langword="null"/> for the top.</param>
/// <param name="Threshold">
/// The width or height in lines below which <paramref name="Alternative"/> applies (<c>&lt;N(ALTERNATIVE)</c>);
/// 0 when there is no alternative.
/// </param>
/// <param name="Alternative">The layout used below <paramref name="Threshold"/>, or <see langword="null"/>.</param>
public sealed record FzfPreviewWindowSpec(
    FzfPreviewPosition Position,
    FzfSize Size,
    FzfBorderStyle Border,
    bool Hidden,
    bool Wrap,
    bool WrapWord,
    bool Cycle,
    bool Follow,
    bool Info,
    long HeaderLines,
    FzfPreviewScroll? Scroll,
    long Threshold,
    FzfPreviewWindowSpec? Alternative)
{
    /// <summary>
    /// fzf's default layout, which <c>default</c> resets to: right, 50%, the scroll position shown, and
    /// <paramref name="defaultBorder"/> (the platform's style, or the one <c>--style full:STYLE</c> named).
    /// </summary>
    /// <param name="defaultBorder">The border style a border option without a style takes.</param>
    /// <returns>The default layout.</returns>
    public static FzfPreviewWindowSpec Default(FzfBorderStyle defaultBorder) =>
        new(FzfPreviewPosition.Right, FzfSize.Percent(50), defaultBorder, false, false, false, false, false, true, 0, null, 0, null);

    /// <summary>The preview window layout the options leave, applying each option in <see cref="FzfOptions.InteractiveOrder"/> in turn.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="platformDefault">
    /// The platform's default border style: <see cref="FzfBorderStyles.WindowsDefault"/> on Windows, otherwise
    /// <see cref="FzfBorderStyles.UnixDefault"/>.
    /// </param>
    /// <returns>The preview window layout.</returns>
    public static FzfPreviewWindowSpec From(FzfOptions options, FzfBorderStyle platformDefault)
    {
        ArgumentNullException.ThrowIfNull(options);
        return StateAfter(options, platformDefault).Spec;
    }

    /// <summary>
    /// The border style <c>default</c> and a border option without a style give once every option is read (fzf's
    /// <c>defaultBorderShape</c>, which <c>--style full:STYLE</c> changes); <see cref="Apply"/> takes it.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="platformDefault">The platform's default border style, as for <see cref="From"/>.</param>
    /// <returns>The border style.</returns>
    public static FzfBorderStyle DefaultBorderFrom(FzfOptions options, FzfBorderStyle platformDefault)
    {
        ArgumentNullException.ThrowIfNull(options);
        return StateAfter(options, platformDefault).DefaultBorder;
    }

    /// <summary>This layout with a <c>--preview-window</c> value applied onto it, as <c>change-preview-window</c> does.</summary>
    /// <param name="layout">The value, such as <c>up,40%,wrap</c>; empty changes nothing.</param>
    /// <param name="defaultBorder">The border style <c>default</c> resets to, from <see cref="DefaultBorderFrom"/>.</param>
    /// <returns>
    /// The layout; its <see cref="Alternative"/> is this layout's own instance unless <paramref name="layout"/> gives
    /// another or resets it.
    /// </returns>
    /// <remarks>Parsing the options has checked every <c>change-preview-window</c> value, so one from a binding is always accepted; another value fzf rejects throws.</remarks>
    public FzfPreviewWindowSpec Apply(string layout, FzfBorderStyle defaultBorder)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return FzfPreviewWindowChecks.ApplyPreviewWindow(this, layout, defaultBorder);
    }

    private static FzfPreviewWindowState StateAfter(FzfOptions options, FzfBorderStyle platformDefault)
    {
        FzfPreviewWindowState start = new(Default(platformDefault), platformDefault);
        return options.InteractiveOrder.Aggregate(start, (state, option) => state.Apply(option.Key, option.Value, platformDefault));
    }
}
