namespace Snip.Bat.Themes.Selection;

/// <summary>A parsed <c>--theme</c> value, bat 0.27.0's <c>ThemePreference</c>.</summary>
/// <param name="Kind">What the value asks for.</param>
/// <param name="Detection">When to detect the colour scheme; meaningful for <see cref="ThemePreferenceKind.Auto"/> only.</param>
/// <param name="FixedName">The theme name, for <see cref="ThemePreferenceKind.Fixed"/> only; <c>default</c> names the default theme.</param>
public sealed record ThemePreference(ThemePreferenceKind Kind, ColourSchemeDetection Detection, string? FixedName)
{
    /// <summary>The preference with no <c>--theme</c>: <c>auto</c>.</summary>
    public static ThemePreference Default { get; } = new(ThemePreferenceKind.Auto, ColourSchemeDetection.Auto, null);

    /// <summary>Parses a <c>--theme</c> value as bat's <c>ThemePreference::new</c> does: <c>auto</c>, <c>auto:always</c>, <c>auto:system</c>, <c>dark</c> and <c>light</c> are keywords, anything else a theme name.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The preference.</returns>
    public static ThemePreference Parse(string value) => value switch
    {
        "auto" => Default,
        "auto:always" => new(ThemePreferenceKind.Auto, ColourSchemeDetection.Always, null),
        "auto:system" => new(ThemePreferenceKind.Auto, ColourSchemeDetection.System, null),
        "dark" => new(ThemePreferenceKind.Dark, ColourSchemeDetection.Auto, null),
        "light" => new(ThemePreferenceKind.Light, ColourSchemeDetection.Auto, null),
        _ => new(ThemePreferenceKind.Fixed, ColourSchemeDetection.Auto, value),
    };
}
