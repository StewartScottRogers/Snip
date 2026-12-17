namespace Snip.Miller.Dsl.Parser;

[TestClass]
public sealed class GoStringQuotingTests
{
    [TestMethod]
    [DataRow("", "\"\"")]
    [DataRow("a\"b\\c", "\"a\\\"b\\\\c\"")]
    [DataRow("\n\t\r", "\"\\n\\t\\r\"")]
    [DataRow("\u0001\u007f", "\"\\x01\\x7f\"")]
    [DataRow("\u00e9", "\"\u00e9\"")]
    public void Quote_Text_EscapesAsGoPercentQ(string text, string expected)
    {
        string quoted = GoStringQuoting.Quote(text);

        Assert.AreEqual(expected, quoted);
    }
}
