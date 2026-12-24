using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.Names.Links;

/// <summary>The styles of the parts of a link's name cell other than the link's own name.</summary>
/// <param name="Arrow">The <c>-&gt;</c> of a link that resolves (<c>xx</c>, <c>1;90</c> by default), also of a tree's branches and an abbreviated hash.</param>
/// <param name="BrokenArrow">The <c>-&gt;</c> of a broken link (<c>or</c>, <c>31</c> by default).</param>
/// <param name="TargetDirectory">The directory part of a resolving link's target, separator included (<c>lp</c>, <c>36</c> by default), also of a FILE's parent.</param>
/// <param name="BrokenTarget">The whole target of a broken link: <c>or</c> overlaid with <c>bO</c> (<c>4;31</c> by default).</param>
/// <param name="Escape">A control character's escape in any name (<c>cc</c>, <c>31</c> by default).</param>
/// <param name="BrokenTargetEscape">A control character's escape in a broken link's target: <c>cc</c> overlaid with <c>bO</c> (<c>4;31</c> by default).</param>
public sealed record LinkStyles(AnsiStyle Arrow, AnsiStyle BrokenArrow, AnsiStyle TargetDirectory, AnsiStyle BrokenTarget, AnsiStyle Escape, AnsiStyle BrokenTargetEscape)
{
    /// <summary>Gets the styles with colours off: every part written bare.</summary>
    public static LinkStyles Plain { get; } = new(AnsiStyle.Plain, AnsiStyle.Plain, AnsiStyle.Plain, AnsiStyle.Plain, AnsiStyle.Plain, AnsiStyle.Plain);

    /// <summary>Reads the styles from a theme.</summary>
    /// <param name="theme">The theme, after <c>LS_COLORS</c> and <c>EZA_COLORS</c>.</param>
    /// <returns>The styles.</returns>
    /// <remarks>
    /// Measured on eza 0.23.5 with <c>EZA_COLORS="or=1;32:bO=4;35"</c>: a broken target is <c>ESC[1;4;35m</c>, so the overlay
    /// adds <c>bO</c>'s attributes to <c>or</c>'s and its colours replace <c>or</c>'s where it has them.
    /// With <c>EZA_COLORS="cc=1;35:or=33;44:bO=4"</c> an escape in it is <c>ESC[1;4;35m</c>: the same overlay on <c>cc</c>.
    /// </remarks>
    public static LinkStyles FromTheme(EzaTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        AnsiStyle broken = theme["or"];
        AnsiStyle overlay = theme["bO"];
        AnsiStyle escape = theme["cc"];
        return new LinkStyles(theme["xx"], broken, theme["lp"], Overlaid(broken, overlay), escape, Overlaid(escape, overlay));
    }

    private static AnsiStyle Overlaid(AnsiStyle style, AnsiStyle overlay) =>
        new(style.Attributes | overlay.Attributes, overlay.Foreground ?? style.Foreground, overlay.Background ?? style.Background);
}
