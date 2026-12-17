namespace Snip.Bat.Themes.Selection;

[TestClass]
public sealed class ThemeOptionsTests
{
    private static readonly Dictionary<string, string> Environment = new()
    {
        ["BAT_THEME"] = "nosuch",
        ["BAT_THEME_DARK"] = "Nord",
        ["BAT_THEME_LIGHT"] = "GitHub",
    };

    [TestMethod]
    public void FromArguments_NoArgumentsAndNoVariables_IsAuto()
    {
        ThemeOptions options = ThemeOptions.FromArguments(null, null, null, _ => null);

        Assert.AreEqual(new ThemeOptions(ThemePreference.Default, null, null), options);
    }

    [TestMethod]
    public void FromArguments_VariablesOnly_AreUsed()
    {
        ThemeOptions options = ThemeOptions.FromArguments(null, null, null, Read);

        Assert.AreEqual(new ThemeOptions(ThemePreference.Parse("nosuch"), "Nord", "GitHub"), options);
    }

    [TestMethod]
    public void FromArguments_CommandLine_OverridesEachVariable()
    {
        ThemeOptions options = ThemeOptions.FromArguments("ansi", "Dracula", "zenburn", Read);

        Assert.AreEqual(new ThemeOptions(ThemePreference.Parse("ansi"), "Dracula", "zenburn"), options);
    }

    [TestMethod]
    public void FromArguments_NullEnvironment_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ThemeOptions.FromArguments(null, null, null, null!));
    }

    private static string? Read(string name) => Environment.GetValueOrDefault(name);
}
