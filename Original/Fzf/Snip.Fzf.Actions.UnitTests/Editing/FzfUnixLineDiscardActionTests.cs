using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>unix-line-discard</c> (ctrl-u) and its spelling <c>line-discard</c> kill from the start to the cursor (measured: <c>ab cd</c>, Left, <c>line-discard</c> prints <c>d</c>; ctrl-u on an empty query logs <c>EOF</c>; ctrl-u with the cursor at the start of <c>an</c> logs nothing). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfUnixLineDiscardActionTests
{
    [TestMethod]
    [DataRow("ctrl-u")]
    [DataRow("ctrl-x")]
    public async Task Execute_KillsFromTheStartToTheCursor(string key)
    {
        EditingHarness harness = new("ab cd", arguments: ["--bind", "ctrl-x:line-discard"]);

        await harness.Press("left", key);

        Assert.AreEqual("|d", harness.Shown);
        Assert.AreEqual("ab c", harness.Query.Editor.KillBuffer);
        Assert.AreEqual("change:d", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_OnAnEmptyQuery_RaisesBackwardEof()
    {
        EditingHarness harness = new();

        await harness.Press("ctrl-u");

        Assert.AreEqual("eof", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_AtTheStartOfAQuery_DoesNothing()
    {
        EditingHarness harness = new("an", cursor: 0);

        await harness.Press("ctrl-u");

        Assert.AreEqual("|an", harness.Shown);
        Assert.IsEmpty(harness.Log);
    }
}
