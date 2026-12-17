namespace Snip.Bat.Themes.Selection;

/// <summary>bat 0.27.0's <c>ThemeOptions</c>: <c>--theme</c>, <c>--theme-dark</c> and <c>--theme-light</c>.</summary>
/// <param name="Theme">The parsed <c>--theme</c>.</param>
/// <param name="ThemeDark">The <c>--theme-dark</c> name, or <see langword="null"/> when not given.</param>
/// <param name="ThemeLight">The <c>--theme-light</c> name, or <see langword="null"/> when not given.</param>
public sealed record ThemeOptions(ThemePreference Theme, string? ThemeDark, string? ThemeLight)
{
    /// <summary>The variable bat reads as <c>--theme</c>.</summary>
    public const string ThemeVariable = "BAT_THEME";

    /// <summary>The variable bat reads as <c>--theme-dark</c>.</summary>
    public const string ThemeDarkVariable = "BAT_THEME_DARK";

    /// <summary>The variable bat reads as <c>--theme-light</c>.</summary>
    public const string ThemeLightVariable = "BAT_THEME_LIGHT";

    /// <summary>Builds the options from the command line's last value of each option and the environment, as bat does: it puts each set variable before the command-line arguments as <c>--theme=&lt;value&gt;</c> and the like, so a command-line value overrides its variable.</summary>
    /// <param name="theme">The command line's <c>--theme</c>, or <see langword="null"/>.</param>
    /// <param name="themeDark">The command line's <c>--theme-dark</c>, or <see langword="null"/>.</param>
    /// <param name="themeLight">The command line's <c>--theme-light</c>, or <see langword="null"/>.</param>
    /// <param name="environment">Reads an environment variable, <see langword="null"/> when it is not set.</param>
    /// <returns>The options.</returns>
    public static ThemeOptions FromArguments(string? theme, string? themeDark, string? themeLight, Func<string, string?> environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        string? themeValue = theme ?? environment(ThemeVariable);
        return new ThemeOptions(
            themeValue is null ? ThemePreference.Default : ThemePreference.Parse(themeValue),
            themeDark ?? environment(ThemeDarkVariable),
            themeLight ?? environment(ThemeLightVariable));
    }
}
