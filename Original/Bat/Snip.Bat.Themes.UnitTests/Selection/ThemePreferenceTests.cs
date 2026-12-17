namespace Snip.Bat.Themes.Selection;

[TestClass]
public sealed class ThemePreferenceTests
{
    [TestMethod]
    [DataRow("auto", ThemePreferenceKind.Auto, ColourSchemeDetection.Auto, null)]
    [DataRow("auto:always", ThemePreferenceKind.Auto, ColourSchemeDetection.Always, null)]
    [DataRow("auto:system", ThemePreferenceKind.Auto, ColourSchemeDetection.System, null)]
    [DataRow("dark", ThemePreferenceKind.Dark, ColourSchemeDetection.Auto, null)]
    [DataRow("light", ThemePreferenceKind.Light, ColourSchemeDetection.Auto, null)]
    [DataRow("default", ThemePreferenceKind.Fixed, ColourSchemeDetection.Auto, "default")]
    [DataRow("Auto", ThemePreferenceKind.Fixed, ColourSchemeDetection.Auto, "Auto")]
    [DataRow("", ThemePreferenceKind.Fixed, ColourSchemeDetection.Auto, "")]
    public void Parse_MatchesBatsKeywords(string value, ThemePreferenceKind kind, ColourSchemeDetection detection, string? fixedName)
    {
        Assert.AreEqual(new ThemePreference(kind, detection, fixedName), ThemePreference.Parse(value));
    }
}
