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

        string selected = ThemeSelector.SelectThemeName(options, null, error);

        Assert.AreEqual(expected, selected);
        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    public void SelectThemeName_AutoSystem_WarnsAndGivesTheDefault()
    {
        using StringWriter error = new();
        ThemeOptions options = ThemeOptions.FromArguments("auto:system", "Nord", null, _ => null);

        string selected = ThemeSelector.SelectThemeName(options, null, error);

        Assert.AreEqual("Monokai Extended", selected);
        Assert.AreEqual("\u001b[33m[bat warning]\u001b[0m: Theme 'auto:system' is only supported on macOS, using default.\n", error.ToString());
    }

    // Where the system's appearance is read; without a colour scheme bat gives its default dark theme.
    [TestMethod]
    [DataRow(ColourScheme.Dark, "Nord")]
    [DataRow(ColourScheme.Light, "GitHub")]
    [DataRow(null, "Monokai Extended")]
    public void SelectThemeName_AutoSystemOnMacOs_FollowsTheSystemsColourScheme(ColourScheme? colourScheme, string expected)
    {
        using StringWriter error = new();
        ThemeOptions options = ThemeOptions.FromArguments("auto:system", "Nord", "GitHub", _ => null);

        string selected = ThemeSelector.SelectThemeName(options, null, error, () => colourScheme);

        Assert.AreEqual(expected, selected);
        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    [DataRow("auto", true, ColourScheme.Dark, "Nord")]
    [DataRow("auto", true, ColourScheme.Light, "GitHub")]
    [DataRow("auto", true, null, "Monokai Extended")]
    [DataRow("auto", false, ColourScheme.Light, "Monokai Extended")]
    [DataRow("auto:always", false, ColourScheme.Light, "GitHub")]
    public void SelectThemeName_Auto_FollowsTheTerminalsColourScheme(string theme, bool shouldDetect, ColourScheme? colourScheme, string expected)
    {
        ThemeOptions options = ThemeOptions.FromArguments(theme, "Nord", "GitHub", _ => null);

        string selected = ThemeSelector.SelectThemeName(options, new FakeColourSchemeDetector(shouldDetect, colourScheme), TextWriter.Null);

        Assert.AreEqual(expected, selected);
    }

    [TestMethod]
    [DataRow("auto:system")]
    [DataRow("dark")]
    [DataRow("light")]
    [DataRow("Nord")]
    public void SelectThemeName_AnythingButAuto_DoesNotAskTheTerminal(string theme)
    {
        FakeColourSchemeDetector detector = new(true, ColourScheme.Light);

        _ = ThemeSelector.SelectThemeName(ThemeOptions.FromArguments(theme, null, null, _ => null), detector, TextWriter.Null);

        Assert.AreEqual(0, detector.Asked);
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

        Assert.ThrowsExactly<ArgumentNullException>(() => ThemeSelector.SelectThemeName(null!, null, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => ThemeSelector.SelectThemeName(options, null, null!));
    }
}
