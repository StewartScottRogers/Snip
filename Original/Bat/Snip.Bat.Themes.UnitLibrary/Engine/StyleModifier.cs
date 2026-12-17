namespace Snip.Bat.Themes.Engine;

/// <summary>The settings of one theme item: each part it sets, or <see langword="null"/> where it leaves the style as it is.</summary>
/// <param name="Foreground">The foreground colour it sets.</param>
/// <param name="Background">The background colour it sets.</param>
/// <param name="FontStyle">The font style it sets, replacing the whole font style.</param>
public sealed record StyleModifier(ThemeColour? Foreground, ThemeColour? Background, FontStyles? FontStyle);
