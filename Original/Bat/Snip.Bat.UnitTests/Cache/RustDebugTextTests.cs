namespace Snip.Bat.Cache;

[TestClass]
public sealed class RustDebugTextTests
{
    // The first was measured: bat printed a cache directory of that name so.
    [TestMethod]
    [DataRow("q'\u00e9\u200b\u0301x\\y", "\"q'\u00e9\\u{200b}\\u{301}x\\\\y\"")]
    [DataRow("a b\"c", "\"a b\\\"c\"")]
    [DataRow("\t\r\n\0\u0001", "\"\\t\\r\\n\\0\\u{1}\"")]
    [DataRow("\u00a0\u2028\u2029\ue000\u0378\u20dd", "\"\\u{a0}\\u{2028}\\u{2029}\\u{e000}\\u{378}\\u{20dd}\"")]
    [DataRow("\U0001f600", "\"\U0001f600\"")]
    public void Quote_Text_EscapesWhatRustEscapes(string text, string expected)
    {
        Assert.AreEqual(expected, RustDebugText.Quote(text));
    }
}
