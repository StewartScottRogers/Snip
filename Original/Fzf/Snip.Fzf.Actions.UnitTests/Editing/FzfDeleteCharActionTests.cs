using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>delete-char</c> deletes the rune at the cursor, and never quits (measured: bound to ctrl-x on an empty query it does nothing and logs nothing). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfDeleteCharActionTests
{
    [TestMethod]
    public async Task Execute_DeletesTheRuneAtTheCursor()
    {
        EditingHarness harness = new("ab", cursor: 0);

        await harness.Press("delete");

        Assert.AreEqual("|b", harness.Shown);
        Assert.AreEqual("change:b", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_OnAnEmptyQuery_DoesNothing()
    {
        EditingHarness harness = new();

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press("delete"));

        Assert.AreEqual(0, harness.Query.QuitRequests);
        Assert.IsEmpty(harness.Log);
    }
}
