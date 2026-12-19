using Snip.Fzf.Options.Typed.Theme;

namespace Snip.Fzf.Render.Theme;

/// <summary>
/// A theme element's colour and attribute bits while the theme is resolved: fzf 0.76.0's <c>tui.ColorAttr</c>,
/// whose bits may also hold <see cref="BoldForce"/>, the bold that <c>--bold</c> (the default) adds.
/// </summary>
/// <param name="Color">The colour, <see cref="FzfColorKind.Undefined"/> when unset.</param>
/// <param name="Attributes">fzf's <c>tui.Attr</c> bits.</param>
internal readonly record struct ThemeColour(FzfColor Color, int Attributes)
{
    /// <summary>fzf's <c>Dim</c>.</summary>
    public const int Dim = (int)FzfTextAttributes.Dim;

    /// <summary>fzf's <c>Underline</c>.</summary>
    public const int Underline = (int)FzfTextAttributes.Underline;

    /// <summary>fzf's <c>Reverse</c>.</summary>
    public const int Reverse = (int)FzfTextAttributes.Reverse;

    /// <summary>fzf's <c>AttrRegular</c>.</summary>
    public const int Regular = (int)FzfTextAttributes.Regular;

    /// <summary>fzf's <c>BoldForce</c>: bold added by <c>--bold</c> rather than by a <c>--color</c> specification.</summary>
    public const int BoldForce = 1 << 10;

    /// <summary>fzf's <c>UnderlineStyleMask</c>: the three underline style bits.</summary>
    public const int UnderlineStyleMask = 0b111 << 13;

    /// <summary>fzf's <c>NewColorAttr()</c>: neither colour nor attributes set.</summary>
    public static ThemeColour Undefined { get; } = new(FzfColor.Undefined, 0);

    /// <summary>Whether a colour is set (<c>IsColorDefined</c>).</summary>
    public bool IsColorDefined => Color.IsDefined;

    /// <summary>Whether an attribute other than <see cref="BoldForce"/> is set (<c>IsAttrDefined</c>).</summary>
    public bool IsAttributeDefined => (Attributes & ~BoldForce) != 0;

    /// <summary>Whether neither a colour nor an attribute is set (<c>IsUndefined</c>).</summary>
    public bool IsUndefined => !IsColorDefined && !IsAttributeDefined;

    /// <summary>The element as the options left it.</summary>
    /// <param name="attribute">The element's colour and attributes.</param>
    /// <returns>The working value.</returns>
    public static ThemeColour From(FzfColorAttribute attribute) => new(attribute.Color, (int)attribute.Attributes);

    /// <summary>
    /// <c>InitTheme</c>'s <c>o(under, over)</c>: <paramref name="over"/>'s colour when it has one, and its attribute
    /// bits, replacing <paramref name="under"/>'s, when it has any.
    /// </summary>
    /// <param name="under">The value inherited from.</param>
    /// <param name="over">The value that wins where it is set.</param>
    /// <returns>The resolved value.</returns>
    public static ThemeColour Overlay(ThemeColour under, ThemeColour over) => new(
        over.IsColorDefined ? over.Color : under.Color,
        over.Attributes != 0 ? over.Attributes : under.Attributes);

    /// <summary>
    /// <c>ColorAttr.Merge</c>: <paramref name="other"/>'s colour when it has one, and its attribute bits merged into
    /// these by <see cref="MergeAttributes"/> when it has any.
    /// </summary>
    /// <param name="other">The value merged over this one.</param>
    /// <returns>The merged value.</returns>
    public ThemeColour Merge(ThemeColour other) => new(
        other.IsColorDefined ? other.Color : Color,
        other.Attributes != 0 ? MergeAttributes(Attributes, other.Attributes) : Attributes);

    /// <summary>
    /// <c>Attr.Merge</c>: <c>regular</c> in <paramref name="over"/> drops every bit of <paramref name="under"/> but
    /// <see cref="BoldForce"/>; otherwise the bits combine, and an underline in <paramref name="over"/> brings its own style.
    /// </summary>
    /// <param name="under">The bits merged into.</param>
    /// <param name="over">The bits merged over them.</param>
    /// <returns>The merged bits.</returns>
    public static int MergeAttributes(int under, int over)
    {
        if ((over & Regular) != 0)
        {
            return (over & ~Regular) | (under & BoldForce);
        }

        int merged = (under & ~Regular) | over;
        return (over & Underline) != 0 ? (merged & ~UnderlineStyleMask) | (over & UnderlineStyleMask) : merged;
    }

    /// <summary>This value with <paramref name="attributes"/> in place of its attribute bits.</summary>
    /// <param name="attributes">The new bits.</param>
    /// <returns>The changed value.</returns>
    public ThemeColour WithAttributes(int attributes) => this with { Attributes = attributes };
}
