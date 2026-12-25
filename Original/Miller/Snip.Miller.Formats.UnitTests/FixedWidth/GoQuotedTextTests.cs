namespace Snip.Miller.Formats.FixedWidth;

[TestClass]
public sealed class GoQuotedTextTests
{
    [TestMethod]
    [DataRow("a\tb\u0001\\", "\"a\\tb\\x01\\\\\"")]
    [DataRow("x\"y", "\"x\\\"y\"")]
    [DataRow("é\u0085", "\"é\\u0085\"")]
    [DataRow("\u00ad\u200b\u2028\u2029\u3000\ue000\uffff b", "\"\\u00ad\\u200b\\u2028\\u2029\\u3000\\ue000\\uffff b\"")]
    [DataRow("\U0001f600\U000e0001", "\"\U0001f600\\U000e0001\"")]
    public void Quote_SpecialCharacters_EscapesThemAsGoDoes(string text, string expected) =>
        Assert.AreEqual(expected, GoQuotedText.Quote(text));

    [TestMethod]
    public void Quote_ByteThatIsNotUtf8_IsItsNumber() => Assert.AreEqual("\"a\\xff\\x80\"", GoQuotedText.Quote("a\udcff\udc80"));
}
