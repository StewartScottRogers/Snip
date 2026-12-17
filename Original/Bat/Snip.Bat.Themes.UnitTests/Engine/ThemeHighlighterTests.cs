namespace Snip.Bat.Themes.Engine;

[TestClass]
public sealed class ThemeHighlighterTests
{
    private static readonly ThemeHighlighter Probe = new(TestThemes.Read(TestThemes.ProbeTheme));

    [TestMethod]
    [DataRow("meta.block.sel keyword.control.sel", 34, DisplayName = "keyword.control (128) beats meta keyword (72)")]
    [DataRow("keyword.control.sel", 34, DisplayName = "the longer single scope beats keyword")]
    [DataRow("string.quoted.sel", 102, DisplayName = "string beats string - meta on an equal score")]
    [DataRow("meta.block.sel string.quoted.sel", 102, DisplayName = "string - meta is excluded under meta")]
    [DataRow("comment.line.sel", 119, DisplayName = "a comma list matches either selector")]
    [DataRow("meta.block.sel keyword.other.sel", 136, DisplayName = "meta.block keyword.other (80) beats keyword (64)")]
    public void StyleFor_ProbeTheme_ResolvesTheForegroundBat0270Gives(string scopes, int red)
    {
        ThemeStyle style = Probe.StyleFor(TestThemes.Stack("source.sel " + scopes));

        Assert.AreEqual(new ThemeColour((byte)red, 0, 0, 255), style.Foreground);
        Assert.AreEqual(FontStyles.None, style.FontStyle);
    }

    [TestMethod]
    public void StyleFor_FontStyleItem_KeepsTheDefaultForeground()
    {
        ThemeStyle style = Probe.StyleFor(TestThemes.Stack("source.sel markup.both.sel"));
        ThemeStyle bold = Probe.StyleFor(TestThemes.Stack("source.sel markup.bold.sel"));

        Assert.AreEqual(new ThemeStyle(new ThemeColour(153, 0, 0, 255), new ThemeColour(0, 0, 0, 255), FontStyles.Bold | FontStyles.Italic | FontStyles.Underline), style);
        Assert.AreEqual(new ThemeStyle(new ThemeColour(16, 32, 48, 255), new ThemeColour(0, 0, 0, 255), FontStyles.Bold), bold);
    }

    [TestMethod]
    public void StyleFor_NoItemMatches_IsTheDefaultStyle()
    {
        ThemeStyle style = Probe.StyleFor(TestThemes.Stack("source.sel"));

        Assert.AreEqual(Probe.DefaultStyle, style);
        Assert.AreEqual(new ThemeColour(16, 32, 48, 255), style.Foreground);
    }

    [TestMethod]
    public void DefaultStyle_ThemeWithoutColours_IsBlackOnWhite()
    {
        ThemeHighlighter highlighter = new(TestThemes.Read(TestThemes.Plist("<key>settings</key><array><dict/></array>")));

        Assert.AreEqual(new ThemeStyle(new ThemeColour(0, 0, 0, 255), new ThemeColour(255, 255, 255, 255), FontStyles.None), highlighter.DefaultStyle);
    }

    [TestMethod]
    public void StyleFor_EmptyScopeSelector_AppliesToEveryStackBelowScoredItems()
    {
        Theme theme = TestThemes.Read(TestThemes.Plist(
            "<key>settings</key><array><dict><key>settings</key><dict><key>foreground</key><string>#102030</string></dict></dict>"
            + TestThemes.Item("keyword", TestThemes.Foreground("#220000"))
            + TestThemes.Item(" ", TestThemes.FontStyle("underline") + TestThemes.Foreground("#330000"))
            + "</array>"));
        ThemeHighlighter highlighter = new(theme);

        ThemeStyle keyword = highlighter.StyleFor(TestThemes.Stack("source.sel keyword.sel"));
        ThemeStyle plain = highlighter.StyleFor(TestThemes.Stack("source.sel"));

        Assert.AreEqual(new ThemeColour(34, 0, 0, 255), keyword.Foreground);
        Assert.AreEqual(FontStyles.Underline, keyword.FontStyle);
        Assert.AreEqual(new ThemeColour(51, 0, 0, 255), plain.Foreground);
    }
}
