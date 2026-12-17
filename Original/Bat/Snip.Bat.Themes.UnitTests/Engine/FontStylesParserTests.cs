namespace Snip.Bat.Themes.Engine;

[TestClass]
public sealed class FontStylesParserTests
{
    [TestMethod]
    [DataRow("bold", FontStyles.Bold)]
    [DataRow(" italic  underline ", FontStyles.Italic | FontStyles.Underline)]
    [DataRow("bold italic underline", FontStyles.Bold | FontStyles.Italic | FontStyles.Underline)]
    [DataRow("normal", FontStyles.None)]
    [DataRow("regular bold", FontStyles.Bold)]
    [DataRow("", FontStyles.None)]
    public void TryParse_KnownWords_ReadsStyles(string text, FontStyles expected)
    {
        bool parsed = FontStylesParser.TryParse(text, out FontStyles styles);

        Assert.IsTrue(parsed);
        Assert.AreEqual(expected, styles);
    }

    [TestMethod]
    public void TryParse_UnknownWord_FailsTheWholeSetting()
    {
        bool parsed = FontStylesParser.TryParse("bold wobble", out FontStyles styles);

        Assert.IsFalse(parsed);
        Assert.AreEqual(FontStyles.None, styles);
    }
}
