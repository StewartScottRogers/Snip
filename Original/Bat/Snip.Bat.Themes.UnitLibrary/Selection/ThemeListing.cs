namespace Snip.Bat.Themes.Selection;

/// <summary>Writes <c>--list-themes</c> without colour, as bat 0.27.0's <c>list_themes</c> does: one name a line, marked with which is the default unless bat loops input through (standard output not a terminal).</summary>
public static class ThemeListing
{
    /// <summary>Writes the theme list.</summary>
    /// <param name="output">Standard output.</param>
    /// <param name="names">The theme names, in order.</param>
    /// <param name="selectedThemeName">The theme name <see cref="ThemeSelector.SelectThemeName"/> chose, marked <c>(default)</c>.</param>
    /// <param name="namesOnly">Whether bat loops through (standard output not a terminal and colour off), which prints the names alone.</param>
    public static void Write(TextWriter output, IEnumerable<string> names, string selectedThemeName, bool namesOnly)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(names);
        foreach (string name in names)
        {
            output.Write(name + (namesOnly ? string.Empty : DefaultMark(name, selectedThemeName)) + "\n");
        }
    }

    private static string DefaultMark(string name, string selectedThemeName) => name switch
    {
        _ when name == selectedThemeName => " (default)",
        ThemeSelector.DefaultDarkTheme => " (default dark)",
        ThemeSelector.DefaultLightTheme => " (default light)",
        _ => string.Empty,
    };
}
