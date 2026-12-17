namespace Snip.Bat.Themes.Selection;

[TestClass]
public sealed class TerminalTextSanitizerTests
{
    [TestMethod]
    [DataRow("plain é", "plain é")]
    [DataRow("a\tb", "a\tb")]
    [DataRow("\0\u001b\n", "^@^[^J")]
    [DataRow("\u007f", "^?")]
    [DataRow("\u0085\u009f", "\\u{85}\\u{9f}")]
    [DataRow("\u00a0", "\u00a0")]
    public void Sanitize_MatchesBat(string text, string expected)
    {
        Assert.AreEqual(expected, TerminalTextSanitizer.Sanitize(text));
    }
}
