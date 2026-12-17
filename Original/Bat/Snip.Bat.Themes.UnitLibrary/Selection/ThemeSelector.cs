namespace Snip.Bat.Themes.Selection;

/// <summary>Chooses the theme's name from the options, bat 0.27.0's <c>theme::theme</c> with standard output not a terminal (ADR-0044): no colour scheme is detected, so <c>auto</c> and <c>auto:always</c> give the default dark theme.</summary>
public static class ThemeSelector
{
    /// <summary>The default theme for a dark colour scheme, or with no colour scheme.</summary>
    public const string DefaultDarkTheme = "Monokai Extended";

    /// <summary>The default theme for a light colour scheme.</summary>
    public const string DefaultLightTheme = "Monokai Extended Light";

    private const string DefaultThemeName = "default";

    /// <summary>The default theme for a colour scheme, bat's <c>default_theme</c>.</summary>
    /// <param name="colourScheme">The colour scheme.</param>
    /// <returns>Its default theme's name.</returns>
    public static string DefaultTheme(ColourScheme colourScheme) =>
        colourScheme == ColourScheme.Light ? DefaultLightTheme : DefaultDarkTheme;

    /// <summary>Chooses the theme's name. <c>auto:system</c> writes bat's warning that it is supported only on macOS, once per call, as bat does each time it chooses.</summary>
    /// <param name="options">The theme options.</param>
    /// <param name="error">Standard error, for the <c>auto:system</c> warning.</param>
    /// <returns>The chosen name, which may name no theme; <see cref="EmbeddedThemes.Resolve"/> warns about that when the theme is loaded.</returns>
    public static string SelectThemeName(ThemeOptions options, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(error);
        return options.Theme.Kind switch
        {
            ThemePreferenceKind.Fixed => NameOrDefault(options.Theme.FixedName!, ColourScheme.Dark),
            ThemePreferenceKind.Dark => NameOrDefault(options.ThemeDark, ColourScheme.Dark),
            ThemePreferenceKind.Light => NameOrDefault(options.ThemeLight, ColourScheme.Light),
            _ => DetectNoColourScheme(options.Theme.Detection, error),
        };
    }

    private static string NameOrDefault(string? name, ColourScheme colourScheme) =>
        name is null or DefaultThemeName ? DefaultTheme(colourScheme) : name;

    private static string DetectNoColourScheme(ColourSchemeDetection detection, TextWriter error)
    {
        if (detection == ColourSchemeDetection.System)
        {
            BatWarning.Write(error, "Theme 'auto:system' is only supported on macOS, using default.");
        }

        return DefaultDarkTheme;
    }
}
