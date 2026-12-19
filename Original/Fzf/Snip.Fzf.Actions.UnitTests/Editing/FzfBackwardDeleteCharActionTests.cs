using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>backward-delete-char</c> deletes the rune before the cursor; on an empty query it raises <c>backward-eof</c> and no change (measured: Backspace on an empty query logs <c>EOF</c> only; with the cursor at the start of <c>ab</c> it logs nothing; <c>bspace:backward-delete-char+put(q)</c> on an empty query logs the change to <c>q</c> before <c>EOF</c>). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfBackwardDeleteCharActionTests
{
    [TestMethod]
    public async Task Execute_DeletesTheRuneBeforeTheCursor_AndRaisesChange()
    {
        EditingHarness harness = new("ab");

        await harness.Press("backspace");

        Assert.AreEqual("a|", harness.Shown);
        Assert.AreEqual("change:a", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_OnAnEmptyQuery_RaisesBackwardEof_AndNoChange()
    {
        EditingHarness harness = new();

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press("backspace"));

        Assert.AreEqual("eof", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_AtTheStartOfAQuery_DoesNothing()
    {
        EditingHarness harness = new("ab", cursor: 0);

        await harness.Press("ctrl-backspace");

        Assert.AreEqual("|ab", harness.Shown);
        Assert.IsEmpty(harness.Log);
    }

    [TestMethod]
    public async Task Execute_OnAnEmptyQuery_ThenAPut_RaisesChangeBeforeBackwardEof()
    {
        EditingHarness harness = new(arguments: ["--bind", "backspace:backward-delete-char+put(q)"]);

        await harness.Press("backspace");

        Assert.AreEqual("change:q|eof", harness.LogText);
    }
}
