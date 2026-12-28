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

    /// <summary>Chooses the theme's name. <c>auto:system</c> follows the system's appearance; where there is none to read it writes
    /// bat's warning that it is supported only on macOS, once per call, as bat does each time it chooses.</summary>
    /// <param name="options">The theme options.</param>
    /// <param name="detector">Asks the terminal for its colour scheme, or <see langword="null"/> to ask nothing, as when the theme will not show.</param>
    /// <param name="error">Standard error, for the <c>auto:system</c> warning.</param>
    /// <param name="readSystemColourScheme">Reads the colour scheme of the system's appearance, <see langword="null"/> when it cannot
    /// be read; itself <see langword="null"/> on a system other than macOS.</param>
    /// <returns>The chosen name, which may name no theme; <see cref="ThemeCatalogue.Resolve"/> warns about that when the theme is loaded.</returns>
    public static string SelectThemeName(
        ThemeOptions options,
        IColourSchemeDetector? detector,
        TextWriter error,
        Func<ColourScheme?>? readSystemColourScheme = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(error);
        return options.Theme.Kind switch
        {
            ThemePreferenceKind.Fixed => NameOrDefault(options.Theme.FixedName!, ColourScheme.Dark),
            ThemePreferenceKind.Dark => NameOrDefault(options.ThemeDark, ColourScheme.Dark),
            ThemePreferenceKind.Light => NameOrDefault(options.ThemeLight, ColourScheme.Light),
            _ => NameForColourScheme(options, DetectColourScheme(options.Theme.Detection, detector, error, readSystemColourScheme)),
        };
    }

    private static string NameOrDefault(string? name, ColourScheme colourScheme) =>
        name is null or DefaultThemeName ? DefaultTheme(colourScheme) : name;

    // Without a colour scheme bat gives its default dark theme, not --theme-dark.
    private static string NameForColourScheme(ThemeOptions options, ColourScheme? colourScheme) => colourScheme is ColourScheme detected
        ? NameOrDefault(detected == ColourScheme.Light ? options.ThemeLight : options.ThemeDark, detected)
        : DefaultDarkTheme;

    private static ColourScheme? DetectColourScheme(
        ColourSchemeDetection detection,
        IColourSchemeDetector? detector,
        TextWriter error,
        Func<ColourScheme?>? readSystemColourScheme)
    {
        if (detection == ColourSchemeDetection.System)
        {
            return ReadSystemColourScheme(error, readSystemColourScheme);
        }

        return detector is not null && (detection == ColourSchemeDetection.Always || detector.ShouldDetect) ? detector.Detect() : null;
    }

    private static ColourScheme? ReadSystemColourScheme(TextWriter error, Func<ColourScheme?>? read)
    {
        if (read is not null)
        {
            return read();
        }

        BatWarning.Write(error, "Theme 'auto:system' is only supported on macOS, using default.");
        return null;
    }
}
