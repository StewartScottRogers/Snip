using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>unix-word-rubout</c> (ctrl-w) and its spelling <c>word-rubout</c> kill back to white space (measured: <c>ab cd</c> then <c>word-rubout</c> prints <c>ab </c>; ctrl-w on an empty query logs <c>EOF</c>). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfUnixWordRuboutActionTests
{
    [TestMethod]
    [DataRow("ctrl-w")]
    [DataRow("ctrl-x")]
    public async Task Execute_KillsBackToWhiteSpace(string key)
    {
        EditingHarness harness = new("ab cd", arguments: ["--bind", "ctrl-x:word-rubout"]);

        await harness.Press(key);

        Assert.AreEqual("ab |", harness.Shown);
        Assert.AreEqual("change:ab ", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_OnAnEmptyQuery_RaisesBackwardEof()
    {
        EditingHarness harness = new();

        await harness.Press("ctrl-w");

        Assert.AreEqual("eof", harness.LogText);
    }
}
