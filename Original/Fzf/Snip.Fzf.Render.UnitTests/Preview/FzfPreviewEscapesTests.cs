namespace Snip.Fzf.Render.Preview;

/// <summary><see cref="FzfPreviewEscapes"/> and <see cref="FzfPreviewPassThroughs"/> on what fzf 0.76.0 takes out of preview text.</summary>
[TestClass]
public sealed class FzfPreviewEscapesTests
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
        Assert.AreEqual(expected, FzfPreviewEscapes.Strip(text));

    [TestMethod]
    [DataRow("plain", "plain", false)]
    [DataRow("a\u001b_Gi=1;AA\u001b\\\rb", "ab", true)]
    [DataRow("a\u001bP0;1q#0-\u001b\\b", "ab", true)]
    [DataRow("a\u001b]1337;File=x:AA\u0007b", "ab", true)]
    [DataRow("a\u001b]1337;File=x:AA\u001b\\b", "ab", true)]
    [DataRow("a\u001bPtmux;\u001b\u001b_GAA\u001b\u001b\\\u001b\\b", "ab", true, DisplayName = "tmux: the wrapped sequence's own doubled end does not end it")]
    [DataRow("a\u001bPtmux;\u001b\u001b]1337;File=x:AA\u0007\u001b\\b", "ab", true)]
    [DataRow("a\u001bPtmux;\u001b\u001b]1337;A\u001bA\u0007\u001b\\b", "ab", false)]
    [DataRow("a\u001b_G\u0001\u001b\\b", "ab", false)]
    [DataRow("a\u001b_Gnoend", "a\u001b_Gnoend", false)]
    public void Extract_Graphics_AreTakenOutAndToldWhenSafe(string line, string text, bool hasPassThrough) =>
        Assert.AreEqual((text, hasPassThrough), FzfPreviewPassThroughs.Extract(line));
}
