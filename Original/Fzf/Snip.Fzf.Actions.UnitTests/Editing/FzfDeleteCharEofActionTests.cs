using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>delete-char/eof</c> (ctrl-d) quits on an empty query (measured: ctrl-d on an empty query exits 130; at the end of <c>ab</c> it does nothing; at its start it leaves <c>b</c>). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfDeleteCharEofActionTests
{
    [TestMethod]
    public async Task Execute_OnAnEmptyQuery_Quits_AndStopsTheRound()
    {
        EditingHarness harness = new();

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.Press("ctrl-d"));

        Assert.AreEqual(1, harness.Query.QuitRequests);
        Assert.IsEmpty(harness.Log);
    }

    [TestMethod]
    public async Task Execute_AtTheEndOfAQuery_DoesNothing()
    {
        EditingHarness harness = new("ab");

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press("ctrl-d"));

        Assert.AreEqual("ab|", harness.Shown);
        Assert.AreEqual(0, harness.Query.QuitRequests);
        Assert.IsEmpty(harness.Log);
    }

    [TestMethod]
    public async Task Execute_AtTheStartOfAQuery_DeletesTheRuneThere()
    {
        EditingHarness harness = new("ab", cursor: 0);

        await harness.Press("ctrl-d");

        Assert.AreEqual("|b", harness.Shown);
        Assert.AreEqual("change:b", harness.LogText);
    }
}
