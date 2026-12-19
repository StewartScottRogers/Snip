using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>backward-delete-char/eof</c> quits on an empty query (measured: bound to Backspace, it exits 130 on an empty query, logging nothing; at the start of <c>ab</c> it does nothing). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfBackwardDeleteCharEofActionTests
{
    [TestMethod]
    public async Task Execute_OnAnEmptyQuery_Quits_AndStopsTheRound()
    {
        EditingHarness harness = new(arguments: ["--bind", "backspace:backward-delete-char/eof+put(never)"]);

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.Press("backspace"));

        Assert.AreEqual(1, harness.Query.QuitRequests);
        Assert.AreEqual("|", harness.Shown);
        Assert.IsEmpty(harness.Log);
    }

    [TestMethod]
    public async Task Execute_AtTheStartOfAQuery_DoesNothing()
    {
        EditingHarness harness = new("ab", cursor: 0, "--bind", "backspace:backward-delete-char/eof");

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press("backspace"));

        Assert.AreEqual("|ab", harness.Shown);
        Assert.AreEqual(0, harness.Query.QuitRequests);
    }

    [TestMethod]
    public async Task Execute_DeletesTheRuneBeforeTheCursor_WithoutBackwardEof()
    {
        EditingHarness harness = new("ab", arguments: ["--bind", "backspace:backward-delete-char/eof"]);

        await harness.Press("backspace");

        Assert.AreEqual("a|", harness.Shown);
        Assert.AreEqual("change:a", harness.LogText);
    }
}
