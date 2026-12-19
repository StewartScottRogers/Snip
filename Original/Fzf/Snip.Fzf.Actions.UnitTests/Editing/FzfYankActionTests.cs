using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>yank</c> (ctrl-y) inserts the last kill at the cursor; with nothing killed it changes nothing. Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfYankActionTests
{
    [TestMethod]
    public async Task Execute_InsertsTheLastKill()
    {
        EditingHarness harness = new("ab cd");

        await harness.Press("ctrl-w", "ctrl-a", "ctrl-y");

        Assert.AreEqual("cd|ab ", harness.Shown);
        Assert.AreEqual("change:ab |change:cdab ", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_WithNothingKilled_DoesNothing()
    {
        EditingHarness harness = new("ab");

        await harness.Press("ctrl-y");

        Assert.AreEqual("ab|", harness.Shown);
        Assert.IsEmpty(harness.Log);
    }
}
