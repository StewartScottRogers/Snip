using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>clear-query</c> empties the query and keeps the kill buffer (measured: <c>ab</c>, ctrl-w, <c>cd</c>, <c>clear-query</c>, ctrl-y prints <c>ab</c>; on an empty query it logs no change). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfClearQueryActionTests
{
    [TestMethod]
    public async Task Execute_EmptiesTheQuery_AndKeepsTheKillBuffer()
    {
        EditingHarness harness = new(arguments: ["--bind", "ctrl-x:clear-query"]);

        await harness.Press("a", "b", "ctrl-w", "c", "d", "ctrl-x", "ctrl-y");

        Assert.AreEqual("ab|", harness.Shown);
        Assert.AreEqual("change:a|change:ab|change:|change:c|change:cd|change:|change:ab", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_OnAnEmptyQuery_RaisesNoChange()
    {
        EditingHarness harness = new(arguments: ["--bind", "ctrl-x:clear-query"]);

        await harness.Press("ctrl-x");

        Assert.IsEmpty(harness.Log);
    }
}
