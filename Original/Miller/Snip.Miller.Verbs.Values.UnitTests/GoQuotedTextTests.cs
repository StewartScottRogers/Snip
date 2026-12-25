namespace Snip.Miller.Verbs.Values;

/// <summary>Every expectation is measured with <c>format-values -s %q</c>, <c>%+q</c> and <c>%#q</c> of the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class GoQuotedTextTests
{
    [TestMethod]
    [DataRow("a \\\u0001\u007f`\t", false, "\"a \\\\\\x01\\x7f`\\t\"")]
    [DataRow("é\U0001f600", false, "\"é\U0001f600\"")]
    [DataRow("é\U0001f600", true, "\"\\u00e9\\U0001f600\"")]
    [DataRow("\u00a0\u200b\u00ad\ufeff\u2028\u2029\ue000\u0378\u0085", false, "\"\\u00a0\\u200b\\u00ad\\ufeff\\u2028\\u2029\\ue000\\u0378\\u0085\"")]
    public void Quote_Text_EscapesWhatGoEscapes(string value, bool asciiOnly, string expected) =>
        Assert.AreEqual(expected, GoQuotedText.Quote(value, asciiOnly));

    [TestMethod]
    [DataRow("a\té\"", true)]
    [DataRow("a`", false)]
    [DataRow("a\n", false)]
    [DataRow("a\u007f", false)]
    [DataRow("a\ufeff", false)]
    public void CanBackquote_Text_IsFalseForWhatBackquotesCannotHold(string value, bool expected) =>
        Assert.AreEqual(expected, GoQuotedText.CanBackquote(value));

    [TestMethod]
    public void Quote_ByteThatIsNotUtf8_IsItsNumber() => Assert.AreEqual("\"a\\xff\"", GoQuotedText.Quote("a\udcff", asciiOnly: false));
}
