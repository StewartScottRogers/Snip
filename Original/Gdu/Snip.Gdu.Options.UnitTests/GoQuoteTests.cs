namespace Snip.Gdu.Options;

[TestClass]
public sealed class GoQuoteTests
{
    [TestMethod]
    [DataRow("a\"\\b", "\"a\\\"\\\\b\"")]
    [DataRow("\a\b\f\n\r\t\v", "\"\\a\\b\\f\\n\\r\\t\\v\"")]
    [DataRow("\u0001\u007f", "\"\\x01\\x7f\"")]
    [DataRow("é", "\"é\"")]
    [DataRow("\u00a0\u200b", "\"\\u00a0\\u200b\"")]
    [DataRow("\U000F0000", "\"\\U000f0000\"")]
    public void Quote_Text_EscapesAsGo(string text, string expected)
    {
        Assert.AreEqual(expected, GoQuote.Quote(text));
    }
}
