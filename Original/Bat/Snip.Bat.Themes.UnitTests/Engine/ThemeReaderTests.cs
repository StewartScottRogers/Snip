namespace Snip.Bat.Themes.Engine;

[TestClass]
public sealed class ThemeReaderTests
{
    private const string Global = "<dict><key>settings</key><dict><key>foreground</key><string>#102030</string><key>gutterForeground</key><string>#abc</string><key>shadow</key><string>none</string><key>width</key><integer>2</integer></dict></dict>";

    [TestMethod]
    public void Read_ProbeTheme_ReadsNameSettingsAndItems()
    {
        Theme theme = TestThemes.Read(TestThemes.ProbeTheme);

        Assert.AreEqual("Sel", theme.Name);
        Assert.AreEqual(new ThemeColour(0, 0, 0, 255), theme.Settings.Colour("background"));
        Assert.HasCount(14, theme.Items);
        Assert.AreEqual(new StyleModifier(new ThemeColour(153, 0, 0, 255), null, FontStyles.Bold | FontStyles.Italic | FontStyles.Underline), theme.Items[10].Style);
    }

    [TestMethod]
    public void Read_GlobalSettings_KeepsOnlyTheColours()
    {
        Theme theme = TestThemes.Read(TestThemes.Plist("<key>settings</key><array>" + Global + "</array>"));

        Assert.IsNull(theme.Name);
        Assert.HasCount(2, theme.Settings.Colours);
        Assert.AreEqual(new ThemeColour(10, 11, 12, 255), theme.Settings.Colour("gutterForeground"));
        Assert.IsNull(theme.Settings.Colour("shadow"));
    }

    [TestMethod]
    [DataRow("<dict/>", "<dict><key>foreground</key><string>#839496</string></dict>", "#839496")]
    [DataRow("<dict><key>settings</key><dict><key>gutterForeground</key><string>#010203</string></dict></dict>", "<dict><key>foreground</key><string>#839496</string></dict>", "#010203")]
    [DataRow("<dict/>", "<dict><key>foreground</key><string>grey</string></dict>", null)]
    [DataRow("<dict/>", "<dict><key>background</key><string>#839496</string></dict>", null)]
    [DataRow("<dict/>", "<string>#839496</string>", null)]
    public void Read_GutterSettings_GiveTheGutterForegroundTheGlobalSettingsLack(string global, string gutter, string? expected)
    {
        Theme theme = TestThemes.Read(TestThemes.Plist("<key>gutterSettings</key>" + gutter + "<key>settings</key><array>" + global + "</array>"));

        ThemeColour? expectedColour = expected is not null && ThemeColour.TryParse(expected, out ThemeColour colour) ? colour : null;
        Assert.AreEqual(expectedColour, theme.Settings.Colour("gutterForeground"));
    }

    [TestMethod]
    public void Read_ItemsSyntectCannotRead_AreSkipped()
    {
        string items = "<string>not a dict</string>"
            + "<dict><key>settings</key><dict/></dict>"
            + "<dict><key>scope</key><integer>1</integer><key>settings</key><dict/></dict>"
            + "<dict><key>scope</key><string>a</string></dict>"
            + "<dict><key>scope</key><string>a</string><key>settings</key><string>x</string></dict>"
            + TestThemes.Item("a", TestThemes.FontStyle("bold wobble"))
            + TestThemes.Item("a", "<key>fontStyle</key><integer>1</integer>")
            + TestThemes.Item("a", TestThemes.Foreground("#12345"))
            + TestThemes.Item("a", "<key>foreground</key><integer>1</integer>")
            + TestThemes.Item("a", "<key>background</key><string>red</string>")
            + TestThemes.Item("kept", "<key>background</key><string>#203040</string>");

        Theme theme = TestThemes.Read(TestThemes.Plist("<key>settings</key><array>" + Global + items + "</array>"));

        Assert.HasCount(1, theme.Items);
        Assert.AreEqual("kept", theme.Items[0].Scope.Selectors[0].SingleScope?.ToString());
        Assert.AreEqual(new StyleModifier(null, new ThemeColour(32, 48, 64, 255), null), theme.Items[0].Style);
    }

    [TestMethod]
    [DataRow("<plist version=\"1.0\"><array/></plist>", "The theme's root is not a dictionary.")]
    [DataRow("<plist version=\"1.0\"><dict><key>name</key><integer>1</integer></dict></plist>", "The theme's name is not a string.")]
    [DataRow("<plist version=\"1.0\"><dict><key>name</key><string>n</string></dict></plist>", "The theme's settings is not an array.")]
    [DataRow("<plist version=\"1.0\"><dict><key>settings</key><dict/></dict></plist>", "The theme's settings is not an array.")]
    [DataRow("<plist version=\"1.0\"><dict><key>settings</key><array/></dict></plist>", "The theme's first settings entry is not a dictionary.")]
    [DataRow("<plist version=\"1.0\"><dict><key>settings</key><array><string>x</string></array></dict></plist>", "The theme's first settings entry is not a dictionary.")]
    [DataRow("<plist version=\"1.0\"><dict><key>settings</key><array><dict><key>settings</key><string>x</string></dict></array></dict></plist>", "The theme's global settings is not a dictionary.")]
    [DataRow("<plist version=\"1.0\"></plist>", "The property list holds no value.")]
    public void Read_NotATheme_Throws(string text, string message)
    {
        ThemeReadException exception = Assert.ThrowsExactly<ThemeReadException>(() => TestThemes.Read(text));

        Assert.AreEqual(message, exception.Message);
    }

    [TestMethod]
    public void Read_NotXml_ThrowsWithTheXmlError()
    {
        ThemeReadException exception = Assert.ThrowsExactly<ThemeReadException>(() => TestThemes.Read("<plist>"));

        Assert.StartsWith("The theme is not XML: ", exception.Message);
        Assert.IsNotNull(exception.InnerException);
    }

    [TestMethod]
    public void ThemeReadException_Constructors_KeepTheirMessage()
    {
        ThemeReadException empty = new();
        ThemeReadException message = new("m");

        Assert.IsNull(empty.InnerException);
        Assert.AreEqual("m", message.Message);
    }
}
