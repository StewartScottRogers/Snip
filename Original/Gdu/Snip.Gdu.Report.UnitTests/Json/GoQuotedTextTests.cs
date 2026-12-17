namespace Snip.Gdu.Report.Json;

/// <summary>Go's strconv.Quote, as gdu's <c>%q</c> messages show names, and the single-quoted character of its JSON syntax errors.</summary>
[TestClass]
public sealed class GoQuotedTextTests
{
    [TestMethod]
    [DataRow("a/b", "\"a/b\"")]
    [DataRow("a\"b\\c", "\"a\\\"b\\\\c\"")]
    [DataRow("a\nb\u0001\u007f", "\"a\\nb\\x01\\x7f\"")]
    [DataRow("é b\u00a0\u00ad", "\"é b\\u00a0\\u00ad\"")]
    [DataRow("\U000E0001\U0001F600", "\"\\U000e0001\U0001F600\"")]
    [DataRow("'", "\"'\"")]
    public void Quote_EscapesAsGoDoes(string text, string expected) => Assert.AreEqual(expected, GoQuotedText.Quote(text));

    [TestMethod]
    [DataRow('\'', "'\\''")]
    [DataRow('"', "'\"'")]
    [DataRow('\\', "'\\\\'")]
    [DataRow('x', "'x'")]
    [DataRow('\t', "'\\t'")]
    [DataRow('\ud800', "'\uFFFD'")]
    public void QuoteCharacter_QuotesAsGoSyntaxErrorsDo(char character, string expected) => Assert.AreEqual(expected, GoQuotedText.QuoteCharacter(character));

    [TestMethod]
    public void Quote_Null_Throws() => Assert.ThrowsExactly<ArgumentNullException>(() => GoQuotedText.Quote(null!));
}
