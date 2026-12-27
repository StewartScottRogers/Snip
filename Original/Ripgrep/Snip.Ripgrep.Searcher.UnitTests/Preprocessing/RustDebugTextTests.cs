namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>Expected texts were measured on rg 16.0.0, in the messages of <c>--debug</c>.</summary>
[TestClass]
public sealed class RustDebugTextTests
{
    [TestMethod]
    [DataRow("plain", "\"plain\"")]
    [DataRow("C:\\dir\\pre.bat", "\"C:\\\\dir\\\\pre.bat\"")]
    [DataRow("say \"hi\"", "\"say \\\"hi\\\"\"")]
    [DataRow("a\nb\rc\td\0e", "\"a\\nb\\rc\\td\\0e\"")]
    [DataRow("bell\u0007", "\"bell\\u{7}\"")]
    [DataRow("it's é", "\"it's é\"")]
    [DataRow("\u001b[31m", "\"\\u{1b}[31m\"")]
    [DataRow("e\u0301", "\"e\\u{301}\"")]
    [DataRow("a\u200bb", "\"a\\u{200b}b\"")]
    [DataRow("a\u00a0b c", "\"a\\u{a0}b c\"")]
    [DataRow("\U0001f600", "\"\U0001f600\"")]
    public void Quote_EscapesAsRustDoes(string text, string expected) => Assert.AreEqual(expected, RustDebugText.Quote(text));

    [TestMethod]
    public void Quote_HalfASurrogatePair_IsEscaped() => Assert.AreEqual("\"\\u{d83d}x\"", RustDebugText.Quote("\ud83dx"));

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Quote_ByteOfANameOnUnix_IsWrittenAsTheByte() => Assert.AreEqual("\"a\\xFF\"", RustDebugText.Quote("a\uDCFF"));

    [TestMethod]
    public void QuoteList_SeparatesWithCommas()
    {
        Assert.AreEqual("[]", RustDebugText.QuoteList([]));
        Assert.AreEqual("[\"-i\", \"-g=\\\"\"]", RustDebugText.QuoteList(["-i", "-g=\""]));
    }
}
