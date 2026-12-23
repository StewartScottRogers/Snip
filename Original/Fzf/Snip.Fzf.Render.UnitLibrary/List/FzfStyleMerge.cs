using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

/// <summary>
/// fzf 0.76.0's <c>tui.Attr.Merge</c> and <c>tui.ColorPair</c> merges (<c>src/tui/tui.go</c>, MIT) on resolved styles. A
/// resolved style has every colour set (the default colour counts as set), so <c>Merge</c> takes the other style's colours;
/// <c>regular</c> in an attribute set replaces the attributes under it instead of adding to them.
/// </summary>
internal static class FzfStyleMerge
{
    private const FzfTextAttributes UnderlineStyles =
        FzfTextAttributes.UnderlineDouble | FzfTextAttributes.UnderlineCurly | FzfTextAttributes.UnderlineDotted | FzfTextAttributes.UnderlineDashed;

    /// <summary><c>Attr.Merge</c>: <paramref name="over"/>'s attributes added to <paramref name="under"/>'s, or alone when it holds <c>regular</c>.</summary>
    public static FzfTextAttributes Merge(FzfTextAttributes under, FzfTextAttributes over)
    {
        if (over.HasFlag(FzfTextAttributes.Regular))
        {
            return over & ~FzfTextAttributes.Regular;
        }

        FzfTextAttributes merged = under | over;
        return over.HasFlag(FzfTextAttributes.Underline) ? (merged & ~UnderlineStyles) | (over & UnderlineStyles) : merged;
    }

    /// <summary><c>Attr.Merge</c> onto drawn attributes.</summary>
    public static CellAttributes Merge(CellAttributes under, FzfTextAttributes over) =>
        over.HasFlag(FzfTextAttributes.Regular) ? CellAttributesOf(over) : under | CellAttributesOf(over);

    /// <summary><c>Attr.Merge</c> of the <c>strip</c> bit alone: whether colours are stripped once <paramref name="over"/> is merged in.</summary>
    public static bool MergeStrip(bool under, FzfTextAttributes over) =>
        over.HasFlag(FzfTextAttributes.Strip) || (under && !over.HasFlag(FzfTextAttributes.Regular));

    /// <summary>The attributes drawn for fzf's attribute set.</summary>
    public static CellAttributes CellAttributesOf(FzfTextAttributes attributes) => ThemeStyleConversion.ToCellAttributes((int)attributes);

    /// <summary><c>ColorPair.Merge</c>: <paramref name="over"/>'s colours, both styles' attributes.</summary>
    public static CellStyle Merge(CellStyle under, CellStyle over) => over with { Attributes = under.Attributes | over.Attributes };

    /// <summary><c>ColorPair.MergeNonDefault</c>: <paramref name="over"/>'s colours where they are not the default, both styles' attributes.</summary>
    public static CellStyle MergeNonDefault(CellStyle under, CellStyle over) => new(
        over.Foreground == TerminalColour.Default ? under.Foreground : over.Foreground,
        over.Background == TerminalColour.Default ? under.Background : over.Background,
        under.Attributes | over.Attributes);

    /// <summary><c>ColorPair.WithBg</c>: the colour of <paramref name="background"/>, which sets one, as the background, and its attributes merged in.</summary>
    public static CellStyle WithBackground(CellStyle style, FzfColorAttribute background) => new(
        style.Foreground,
        ThemeStyleConversion.ToTerminalColour(background.Color),
        Merge(style.Attributes, background.Attributes));

    /// <summary><c>ColorPair.HasBg</c>: whether the style shows a background colour, the foreground's when reversed.</summary>
    public static bool HasBackground(CellStyle style) =>
        (style.Attributes.HasFlag(CellAttributes.Reverse) ? style.Foreground : style.Background) != TerminalColour.Default;
}
