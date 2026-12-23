namespace Snip.Miller.Dsl.Parser;

/// <summary>The non-ASCII rows are what mlr 6.24.0 writes for the text as an unexpected name.</summary>
[TestClass]
public sealed class GoStringQuotingTests
{
    [TestMethod]
    [DataRow("", "\"\"")]
    [DataRow("a\"b\\c 'd'", "\"a\\\"b\\\\c 'd'\"")]
    [DataRow("\n\t\r", "\"\\n\\t\\r\"")]
    [DataRow("\u0001\u007f", "\"\\x01\\x7f\"")]
    [DataRow("\u00e9\u4e2d\u0300", "\"\u00e9\u4e2d\u0300\"")]
    [DataRow("\u00a0\u00ad\u0378\u2003", "\"\\u00a0\\u00ad\\u0378\\u2003\"")]
    [DataRow("\u200b\u2028\u2029\ue000\ufeff", "\"\\u200b\\u2028\\u2029\\ue000\\ufeff\"")]
    [DataRow("\U0001F600", "\"\U0001F600\"")]
    [DataRow("\U000E0001\U0010FFFF", "\"\\U000e0001\\U0010ffff\"")]
    [DataRow("\ufffd", "\"\ufffd\"")]
    public void Quote_Text_EscapesAsGoPercentQ(string text, string expected)
    {
        string quoted = GoStringQuoting.Quote(text);

        Assert.AreEqual(expected, quoted);
    }

    [TestMethod]
    [DataRow("'", "'\\''")]
    [DataRow("\"", "'\"'")]
    [DataRow("\\", "'\\\\'")]
    [DataRow("\0", "'\\x00'")]
    public void QuoteCharacter_Character_EscapesTheSingleQuoteAndNotTheDouble(string character, string expected)
    {
        Assert.AreEqual(expected, GoStringQuoting.QuoteCharacter(character));
    }
}
