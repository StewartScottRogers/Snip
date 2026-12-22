namespace Snip.Miller.Formats.FixedWidth;

[TestClass]
public sealed class GoQuotedTextTests
{
    [TestMethod]
    [DataRow("a\tb\u0001\\", "\"a\\tb\\x01\\\\\"")]
    [DataRow("x\"y", "\"x\\\"y\"")]
    [DataRow("é\u0085", "\"é\\u0085\"")]
    public void Quote_SpecialCharacters_EscapesThemAsGoDoes(string text, string expected) =>
        Assert.AreEqual(expected, GoQuotedText.Quote(text));
}
