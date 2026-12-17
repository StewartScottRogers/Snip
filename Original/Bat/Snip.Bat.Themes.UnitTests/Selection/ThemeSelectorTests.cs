namespace Snip.Bat.Themes.Selection;

[TestClass]
public sealed class ThemeSelectorTests
{
    [TestMethod]
    [DataRow(null, null, null, "Monokai Extended")]
    [DataRow("auto", "Nord", "GitHub", "Monokai Extended")]
    [DataRow("auto:always", "Nord", "GitHub", "Monokai Extended")]
    [DataRow("Nord", "Dracula", "GitHub", "Nord")]
    [DataRow("nosuch", null, null, "nosuch")]
    [DataRow("default", null, null, "Monokai Extended")]
    [DataRow("dark", null, null, "Monokai Extended")]
    [DataRow("dark", "Dracula", "GitHub", "Dracula")]
    [DataRow("dark", "default", null, "Monokai Extended")]
    [DataRow("light", null, null, "Monokai Extended Light")]
    [DataRow("light", "Dracula", "GitHub", "GitHub")]
    [DataRow("light", null, "default", "Monokai Extended Light")]
    public void SelectThemeName_MatchesBat(string? theme, string? themeDark, string? themeLight, string expected)
    {
        using StringWriter error = new();
        ThemeOptions options = ThemeOptions.FromArguments(theme, themeDark, themeLight, _ => null);

        string selected = ThemeSelector.SelectThemeName(options, error);

        Assert.AreEqual(expected, selected);
        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    public void SelectThemeName_AutoSystem_WarnsAndGivesTheDefault()
    {
        using StringWriter error = new();
        ThemeOptions options = ThemeOptions.FromArguments("auto:system", "Nord", null, _ => null);

        string selected = ThemeSelector.SelectThemeName(options, error);

        Assert.AreEqual("Monokai Extended", selected);
        Assert.AreEqual("\u001b[33m[bat warning]\u001b[0m: Theme 'auto:system' is only supported on macOS, using default.\n", error.ToString());
    }

    [TestMethod]
    public void DefaultTheme_PerColourScheme()
    {
        Assert.AreEqual("Monokai Extended", ThemeSelector.DefaultTheme(ColourScheme.Dark));
        Assert.AreEqual("Monokai Extended Light", ThemeSelector.DefaultTheme(ColourScheme.Light));
    }

    [TestMethod]
    public void SelectThemeName_NullArguments_Throw()
    {
        ThemeOptions options = new(ThemePreference.Default, null, null);

        Assert.ThrowsExactly<ArgumentNullException>(() => ThemeSelector.SelectThemeName(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => ThemeSelector.SelectThemeName(options, null!));
    }
}
