namespace Snip.Bat.Themes.Selection;

/// <summary>Chooses the theme's name from the options, bat 0.27.0's <c>theme::theme</c>: <c>auto</c> and <c>auto:always</c> follow the terminal's colour scheme (ADR-0217).</summary>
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
    /// <param name="detector">Asks the terminal for its colour scheme, or <see langword="null"/> to ask nothing, as when the theme will not show.</param>
    /// <param name="error">Standard error, for the <c>auto:system</c> warning.</param>
    /// <returns>The chosen name, which may name no theme; <see cref="EmbeddedThemes.Resolve"/> warns about that when the theme is loaded.</returns>
    public static string SelectThemeName(ThemeOptions options, IColourSchemeDetector? detector, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(error);
        return options.Theme.Kind switch
        {
            ThemePreferenceKind.Fixed => NameOrDefault(options.Theme.FixedName!, ColourScheme.Dark),
            ThemePreferenceKind.Dark => NameOrDefault(options.ThemeDark, ColourScheme.Dark),
            ThemePreferenceKind.Light => NameOrDefault(options.ThemeLight, ColourScheme.Light),
            _ => NameForColourScheme(options, DetectColourScheme(options.Theme.Detection, detector, error)),
        };
    }

    private static string NameOrDefault(string? name, ColourScheme colourScheme) =>
        name is null or DefaultThemeName ? DefaultTheme(colourScheme) : name;

    // Without a colour scheme bat gives its default dark theme, not --theme-dark.
    private static string NameForColourScheme(ThemeOptions options, ColourScheme? colourScheme) => colourScheme is ColourScheme detected
        ? NameOrDefault(detected == ColourScheme.Light ? options.ThemeLight : options.ThemeDark, detected)
        : DefaultDarkTheme;

    private static ColourScheme? DetectColourScheme(ColourSchemeDetection detection, IColourSchemeDetector? detector, TextWriter error)
    {
        if (detection == ColourSchemeDetection.System)
        {
            BatWarning.Write(error, "Theme 'auto:system' is only supported on macOS, using default.");
            return null;
        }

        return detector is not null && (detection == ColourSchemeDetection.Always || detector.ShouldDetect) ? detector.Detect() : null;
    }
}
