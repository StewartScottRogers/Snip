namespace Snip.Fzf.Terminal.Ansi;

/// <summary><see cref="FzfAnsiEscapes"/> on what fzf 0.76.0 takes out of text with colour codes.</summary>
[TestClass]
public sealed class FzfAnsiEscapesTests
{
    [TestMethod]
    [DataRow("a\u001b[1;31mb\u001b(Bc", "abc")]
    [DataRow("a\u001b]0;title\u0007b\u001b]8;;http://x\u001b\\link\u001b]8;;\u001b\\", "ablink")]
    [DataRow("a\u001b]8;;\u001bb", "ab")]
    [DataRow("a\u001b]nob", "anob")]
    [DataRow("aX\bY", "aY")]
    [DataRow("a😀\bb\u001b😀c", "abc")]
    [DataRow("s\u000ei\u000fn", "sin")]
    [DataRow("a\u001b", "a\u001b")]
    public void Strip_EscapeSequences_LeavesTheText(string text, string expected) =>
        Assert.AreEqual(expected, FzfAnsiEscapes.Strip(text));
}
