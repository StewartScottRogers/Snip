using Snip.Fzf.Options;

namespace Snip.Fzf.Render.Theme;

/// <summary>
/// The settings besides the theme that fzf 0.76.0's <c>tui.InitTheme</c> reads when it resolves the styles.
/// </summary>
/// <param name="Bold">fzf's <c>--bold</c> (the default; <c>--no-bold</c> turns it off): the current line, its matches, the prompt, the query, the pointer and the spinner are drawn bold unless their colour says <c>regular</c>.</param>
/// <param name="Black">fzf's <c>--black</c>: the background is ANSI black (0), over any <c>bg</c> a <c>--color</c> gives.</param>
/// <param name="HasInputWindow">Whether the input section has its own border (<c>--input-border</c>), so <c>input-bg</c> applies; otherwise the input takes the list's background.</param>
/// <param name="HasHeaderWindow">Whether the header has its own section (<c>--header-border</c> or <c>--header-lines-border</c>), so <c>header-bg</c> applies; otherwise the header takes the list's background.</param>
/// <param name="HeaderInline">Whether the header's border is drawn <c>inline</c> in the list's border, so it takes the list border's colour.</param>
/// <param name="FooterInline">Whether the footer's border is drawn <c>inline</c> in the list's border, so it takes the list border's colour.</param>
public sealed record FzfStyleSettings(
    bool Bold,
    bool Black,
    bool HasInputWindow,
    bool HasHeaderWindow,
    bool HeaderInline,
    bool FooterInline)
{
    /// <summary>fzf's defaults: bold on, no <c>--black</c>, and no input, header or footer section of its own.</summary>
    public static FzfStyleSettings Default { get; } = new(true, false, false, false, false, false);

    /// <summary>
    /// The settings the options give: <see cref="Default"/>, with <see cref="Bold"/> off when <c>--no-bold</c> is
    /// given. The sections' borders are the layout's to set.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The settings.</returns>
    public static FzfStyleSettings From(FzfOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return Default with { Bold = !options.InteractiveSettings.ContainsKey("no-bold") };
    }
}
