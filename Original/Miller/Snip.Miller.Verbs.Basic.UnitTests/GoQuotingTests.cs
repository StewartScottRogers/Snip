namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class GoQuotingTests
{
    [TestMethod]
    [DataRow("x", "\"x\"")]
    [DataRow("a\"b\\c", "\"a\\\"b\\\\c\"")]
    [DataRow("\a\b\f\n\r\t\v", "\"\\a\\b\\f\\n\\r\\t\\v\"")]
    [DataRow("\u0001\u007f", "\"\\x01\\x7f\"")]
    [DataRow("\u0085é", "\"\\u0085é\"")]
    public void Quote_Text_QuotesAsGoPercentQ(string text, string expected)
    {
        string quoted = GoQuoting.Quote(text);

        Assert.AreEqual(expected, quoted);
    }
}
