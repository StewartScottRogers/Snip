namespace Snip.Fzf.Render.Preview;

/// <summary><see cref="FzfPreviewPassThroughs"/> on what fzf 0.76.0 takes out of preview text.</summary>
[TestClass]
public sealed class FzfPreviewPassThroughsTests
{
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
    public void Extract_Graphics_AreTakenOutAndKeptWhenSafe(string line, string text, bool isPassedOn)
    {
        (string left, IReadOnlyList<string> passThroughs) = FzfPreviewPassThroughs.Extract(line);

        Assert.AreEqual((text, isPassedOn ? 1 : 0), (left, passThroughs.Count));
    }
}
