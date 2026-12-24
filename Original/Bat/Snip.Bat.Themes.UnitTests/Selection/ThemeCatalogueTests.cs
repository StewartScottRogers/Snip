using Snip.Bat.Themes.Engine;

namespace Snip.Bat.Themes.Selection;

/// <summary>Looking a theme up among the embedded ones and the user's own. The warnings are bat 0.27.0's.</summary>
[TestClass]
public sealed class ThemeCatalogueTests
{
    private const string Yellow = "\u001b[33m[bat warning]\u001b[0m: ";

    private static readonly Dictionary<string, string> Custom = new()
    {
        ["Mine"] = TestThemes.ProbeTheme,
        ["Dracula"] = TestThemes.Plist("<key>name</key><string>Replaced</string><key>settings</key><array><dict/></array>"),
        ["Broken"] = "x",
    };

    [TestMethod]
    public void Resolve_KnownName_LoadsItWithoutWarning()
    {
        using StringWriter error = new();

        Theme theme = ThemeCatalogue.Embedded.Resolve("Dracula", error);

        Assert.AreEqual("Dracula", theme.Name);
        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    [DataRow("ansi-dark")]
    [DataRow("ansi-light")]
    public void Resolve_DeprecatedAnsiName_WarnsAndGivesAnsi(string name)
    {
        using StringWriter error = new();

        Theme theme = ThemeCatalogue.Embedded.Resolve(name, error);

        Assert.AreEqual(EmbeddedThemes.Load("ansi"), theme, new ThemeNameComparer());
        Assert.AreEqual(Yellow + "Theme '" + name + "' is deprecated, using 'ansi' instead.\n", error.ToString());
    }

    [TestMethod]
    [DataRow("nosuch")]
    [DataRow("DarkNeon")]
    public void Resolve_UnknownName_WarnsAndGivesMonokaiExtended(string name)
    {
        using StringWriter error = new();

        Theme theme = ThemeCatalogue.Embedded.Resolve(name, error);

        Assert.AreEqual("Monokai Extended", theme.Name);
        Assert.AreEqual(Yellow + $"Unknown theme '{name}', using default.\n", error.ToString());
    }

    [TestMethod]
    public void Resolve_UnknownNameWithAnEscape_WarnsWithTheEscapeMadeVisible()
    {
        using StringWriter error = new();

        ThemeCatalogue.Embedded.Resolve("a\u001bb", error);

        Assert.AreEqual(Yellow + "Unknown theme 'a^[b', using default.\n", error.ToString());
    }

    [TestMethod]
    public void Resolve_EmptyName_GivesMonokaiExtendedWithoutWarning()
    {
        using StringWriter error = new();

        Theme theme = ThemeCatalogue.Embedded.Resolve(string.Empty, error);

        Assert.AreEqual("Monokai Extended", theme.Name);
        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    public void Resolve_CustomTheme_IsReadAndReplacesAnEmbeddedOneOfItsName()
    {
        ThemeCatalogue themes = new(Custom, includesEmbedded: true);
        using StringWriter error = new();

        Assert.AreEqual("Sel", themes.Resolve("Mine", error).Name);
        Assert.AreEqual("Replaced", themes.Resolve("Dracula", error).Name);
        Assert.AreEqual("Nord", themes.Resolve("Nord", error).Name);
        Assert.ThrowsExactly<ThemeReadException>(() => themes.Resolve("Broken", error));
        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    public void Names_AreInOrdinalOrderAndEachOnce()
    {
        CollectionAssert.AreEqual(new[] { "Broken", "Dracula", "Mine" }, new ThemeCatalogue(Custom, includesEmbedded: false).Names.ToArray());
        CollectionAssert.AreEqual(EmbeddedThemes.Names.Append("Mine").Append("Broken").Order(StringComparer.Ordinal).ToArray(), new ThemeCatalogue(Custom, includesEmbedded: true).Names.ToArray());
        CollectionAssert.AreEqual(EmbeddedThemes.Names.ToArray(), ThemeCatalogue.Embedded.Names.ToArray());
    }

    // bat warns, then panics.
    [TestMethod]
    [DataRow("nosuch", "Unknown theme 'nosuch', using default.\n")]
    [DataRow("", "")]
    public void Resolve_NoDefaultTheme_WarnsAndThrows(string name, string warning)
    {
        using StringWriter error = new();

        ThemeReadException missing = Assert.ThrowsExactly<ThemeReadException>(() => new ThemeCatalogue(Custom, includesEmbedded: false).Resolve(name, error));

        Assert.AreEqual("something is very wrong if the default theme is missing", missing.Message);
        Assert.AreEqual(warning.Length == 0 ? string.Empty : Yellow + warning, error.ToString());
    }

    private sealed class ThemeNameComparer : IEqualityComparer<Theme>
    {
        public bool Equals(Theme? x, Theme? y) => x?.Name == y?.Name && x?.Items.Count == y?.Items.Count;

        public int GetHashCode(Theme obj) => 0;
    }
}
