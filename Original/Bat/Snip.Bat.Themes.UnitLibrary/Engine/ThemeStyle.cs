namespace Snip.Bat.Themes.Engine;

/// <summary>The style a theme gives a scope stack.</summary>
/// <param name="Foreground">The foreground colour.</param>
/// <param name="Background">The background colour.</param>
/// <param name="FontStyle">The font style.</param>
public readonly record struct ThemeStyle(ThemeColour Foreground, ThemeColour Background, FontStyles FontStyle);
