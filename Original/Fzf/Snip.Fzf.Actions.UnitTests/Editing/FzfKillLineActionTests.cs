using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>kill-line</c> kills to the end of the query (measured: <c>ab cd</c>, Left Left, <c>kill-line</c>, ctrl-a, ctrl-y prints <c>cdab </c>, logging changes to <c>ab </c> and <c>cdab </c>). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfKillLineActionTests
{
    [TestMethod]
    public async Task Execute_KillsToTheEnd_AndYankPutsItBackWhereTheCursorIs()
    {
        EditingHarness harness = new("ab cd", arguments: ["--bind", "ctrl-x:kill-line"]);

        await harness.Press("left", "left", "ctrl-x", "ctrl-a", "ctrl-y");

        Assert.AreEqual("cd|ab ", harness.Shown);
        Assert.AreEqual("change:ab |change:cdab ", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_AtTheEnd_DoesNothing()
    {
        EditingHarness harness = new("ab", arguments: ["--bind", "ctrl-x:kill-line"]);

        await harness.Press("ctrl-x");

        Assert.AreEqual("ab|", harness.Shown);
        Assert.IsEmpty(harness.Log);
    }
}
