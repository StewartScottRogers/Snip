using System.Reflection;
using Snip.Bat.Themes.Engine;

namespace Snip.Bat.Themes.Selection;

/// <summary>The themes bat 0.27.0 bundles that may be embedded (Bat.md, ADR-0044), read from this assembly's resources.</summary>
public static class EmbeddedThemes
{
    private const string ThemePrefix = "Snip.Bat.Themes.Assets.Themes.";
    private const string ThemeSuffix = ".tmTheme";
    private const string AcknowledgementsResource = "Snip.Bat.Themes.Assets.Acknowledgements.txt";

    private static readonly Assembly ResourceAssembly = typeof(EmbeddedThemes).Assembly;

    /// <summary>Gets the embedded themes' names in bat's order (ordinal, as its <c>BTreeMap</c> keeps them).</summary>
    public static IReadOnlyList<string> Names { get; } = ReadNames();

    /// <summary>Tells whether a theme of that exact name is embedded.</summary>
    /// <param name="name">The theme name.</param>
    /// <returns><see langword="true"/> when it is embedded.</returns>
    public static bool Contains(string name) => Names.Contains(name, StringComparer.Ordinal);

    /// <summary>Reads an embedded theme.</summary>
    /// <param name="name">The theme name.</param>
    /// <returns>The theme.</returns>
    /// <exception cref="KeyNotFoundException">No theme of that name is embedded.</exception>
    public static Theme Load(string name)
    {
        if (!Contains(name))
        {
            throw new KeyNotFoundException($"No theme named '{name}' is embedded.");
        }

        using Stream stream = ResourceAssembly.GetManifestResourceStream(ThemePrefix + name + ThemeSuffix)!;
        using StreamReader reader = new(stream);
        return ThemeReader.Read(reader);
    }

    /// <summary>Reads the embedded themes' licence notices.</summary>
    /// <returns>The acknowledgements text.</returns>
    public static string ReadAcknowledgements()
    {
        using Stream stream = ResourceAssembly.GetManifestResourceStream(AcknowledgementsResource)!;
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }

    private static string[] ReadNames() =>
        [.. ResourceAssembly.GetManifestResourceNames()
            .Where(resource => resource.StartsWith(ThemePrefix, StringComparison.Ordinal))
            .Select(resource => resource[ThemePrefix.Length..^ThemeSuffix.Length])
            .Order(StringComparer.Ordinal)];
}
