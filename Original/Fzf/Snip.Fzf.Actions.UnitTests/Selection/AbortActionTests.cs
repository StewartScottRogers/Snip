using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Selection;

// Measured with the pinned fzf 0.76.0 under script in WSL on 2026-12-18, input "a b c" (see AcceptActionTests).
[TestClass]
public sealed class AbortActionTests
{
    [TestMethod]
    public async Task Abort_ExitsWithCode130_AndStopsTheList()
    {
        // fzf: Esc, ctrl-c, and "b" then Esc under --print-query print nothing, exit 130.
        SelectionHarness harness = new("a|b|c");
        harness.Editor.ChangeQuery("b");

        Assert.AreEqual(FzfActionResult.Stop, await harness.Run("abort"));

        Assert.AreSame(FzfExitRequest.Abort, harness.Finder.ExitRequest);
    }

    [TestMethod]
    public async Task AbortThenAccept_OnlyAborts()
    {
        // fzf --bind ctrl-x:abort+accept: ctrl-x exits 130.
        SelectionHarness harness = new("a|b|c", 0, "--bind=ctrl-x:abort+accept");

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.Press("ctrl-x"));

        Assert.AreEqual(130, harness.Finder.ExitRequest!.ExitCode);
    }

    [TestMethod]
    public async Task Cancel_WithAQuery_ClearsItIntoTheKillBuffer_AndTheListGoesOn()
    {
        // fzf --bind ctrl-x:cancel: "b", ctrl-x, Enter prints a; "b", ctrl-x, ctrl-y, Enter prints b.
        SelectionHarness harness = new("a|b|c");
        harness.Editor.ChangeQuery("b");

        Assert.AreEqual(FzfActionResult.Continue, await harness.Run("cancel"));

        Assert.AreEqual(string.Empty, harness.Editor.Text);
        Assert.AreEqual("b", harness.Editor.KillBuffer);
        Assert.IsEmpty(harness.Finder.ExitRequests);
    }

    [TestMethod]
    public async Task Cancel_WithAnEmptyQuery_Aborts()
    {
        // fzf --bind ctrl-x:cancel: ctrl-x exits 130.
        SelectionHarness harness = new("a|b|c");

        Assert.AreEqual(FzfActionResult.Stop, await harness.Run("cancel"));

        Assert.AreEqual(130, harness.Finder.ExitRequest!.ExitCode);
    }

    [TestMethod]
    public async Task Close_ClosesThePreviewFirst_ThenAborts()
    {
        // fzf --preview 'echo hi' --bind ctrl-x:close: ctrl-x, Enter prints a; ctrl-x ctrl-x exits 130.
        SelectionHarness harness = new("a|b|c");
        harness.Finder.IsPreviewShown = true;

        Assert.AreEqual(FzfActionResult.Continue, await harness.Run("close"));
        Assert.IsFalse(harness.Finder.IsPreviewShown);
        Assert.IsEmpty(harness.Finder.ExitRequests);

        Assert.AreEqual(FzfActionResult.Stop, await harness.Run("close"));
        Assert.AreEqual(130, harness.Finder.ExitRequest!.ExitCode);
    }

    [TestMethod]
    public async Task Close_WithoutAPreview_Aborts()
    {
        // fzf --bind ctrl-x:close: ctrl-x exits 130.
        SelectionHarness harness = new("a|b|c");

        Assert.AreEqual(FzfActionResult.Stop, await harness.Run("close"));

        Assert.AreSame(FzfExitRequest.Abort, harness.Finder.ExitRequest);
    }

    [TestMethod]
    public async Task Ignore_DoesNothing()
    {
        // fzf --bind ctrl-x:ignore: ctrl-x, Enter prints a.
        SelectionHarness harness = new("a|b|c", 0, "--bind=ctrl-x:ignore");

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press("ctrl-x"));

        Assert.IsEmpty(harness.Finder.ExitRequests);
        Assert.AreEqual("a", harness.Current);
    }
}
