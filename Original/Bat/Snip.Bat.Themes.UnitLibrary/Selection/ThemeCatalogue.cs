using Snip.Bat.Themes.Engine;

namespace Snip.Bat.Themes.Selection;

/// <summary>The themes of one run, the embedded ones and the user's own, and bat's <c>HighlightingAssets::get_theme</c> lookup over them.
/// A theme of the user's replaces an embedded one of the same name.</summary>
public sealed class ThemeCatalogue
{
    private readonly IReadOnlyDictionary<string, string> customThemes;
    private readonly Lazy<string[]> names;

    /// <summary>Holds the given themes.</summary>
    /// <param name="customThemes">The <c>.tmTheme</c> texts of the user's own themes by name; each is read only when it is used.</param>
    /// <param name="includesEmbedded">Whether the embedded themes are there too.</param>
    public ThemeCatalogue(IReadOnlyDictionary<string, string> customThemes, bool includesEmbedded)
    {
        ArgumentNullException.ThrowIfNull(customThemes);
        this.customThemes = customThemes;
        names = new(() => [.. customThemes.Keys.Union(includesEmbedded ? EmbeddedThemes.Names : [], StringComparer.Ordinal).Order(StringComparer.Ordinal)]);
    }

    /// <summary>Gets the embedded themes alone.</summary>
    public static ThemeCatalogue Embedded { get; } = new(new Dictionary<string, string>(), includesEmbedded: true);

    /// <summary>Gets the themes' names in bat's order (ordinal, as its <c>BTreeMap</c> keeps them).</summary>
    public IReadOnlyList<string> Names => names.Value;

    /// <summary>Finds a theme as bat's <c>get_theme</c> does: <c>ansi-light</c> and <c>ansi-dark</c> warn that they are deprecated and give <c>ansi</c>; any other unknown name but the empty one warns <c>Unknown theme</c> (the name made safe for the terminal) and gives the default dark theme.</summary>
    /// <param name="name">The chosen theme name.</param>
    /// <param name="error">Standard error, for the warnings.</param>
    /// <returns>The theme.</returns>
    /// <exception cref="ThemeReadException">The theme cannot be read, or the default theme is needed and is not there, where bat panics.</exception>
    public Theme Resolve(string name, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(error);
        if (Contains(name))
        {
            return Load(name);
        }

        if (name is "ansi-light" or "ansi-dark")
        {
            BatWarning.Write(error, $"Theme '{name}' is deprecated, using 'ansi' instead.");
            return Resolve("ansi", error);
        }

        return LoadDefault(name, error);
    }

    private Theme LoadDefault(string unknownName, TextWriter error)
    {
        if (unknownName.Length != 0)
        {
            BatWarning.Write(error, $"Unknown theme '{TerminalTextSanitizer.Sanitize(unknownName)}', using default.");
        }

        return Contains(ThemeSelector.DefaultDarkTheme)
            ? Load(ThemeSelector.DefaultDarkTheme)
            : throw new ThemeReadException("something is very wrong if the default theme is missing");
    }

    private bool Contains(string name) => Names.Contains(name, StringComparer.Ordinal);

    private Theme Load(string name)
    {
        if (!customThemes.TryGetValue(name, out string? text))
        {
            return EmbeddedThemes.Load(name);
        }

        using StringReader reader = new(text);
        return ThemeReader.Read(reader);
    }
}
