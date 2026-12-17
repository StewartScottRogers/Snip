namespace Snip.Bat.Themes.Selection;

/// <summary>A terminal's colour scheme, bat's <c>ColorScheme</c>: it picks <c>--theme-dark</c> or <c>--theme-light</c> and the default theme.</summary>
public enum ColourScheme
{
    /// <summary>Light text on a dark background.</summary>
    Dark,

    /// <summary>Dark text on a light background.</summary>
    Light,
}
