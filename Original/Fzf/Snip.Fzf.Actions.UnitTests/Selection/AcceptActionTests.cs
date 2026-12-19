using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Selection;

// Measured with the pinned fzf 0.76.0 under script in WSL (40 by 10, keys 0.4 s apart, standard output and the exit code
// read) on 2026-12-18. Input "a b c": the empty query lists a first, under the cursor; Up moves to b.
[TestClass]
public sealed class AcceptActionTests
{
    [TestMethod]
    public async Task Accept_PrintsTheItemUnderTheCursor_AndStopsTheList()
    {
        // fzf: Enter prints a, exit 0.
        SelectionHarness harness = new("a|b|c");

        Assert.AreEqual(FzfActionResult.Stop, await harness.Run("accept"));

        Assert.AreEqual(FzfExitKind.Accepted, harness.Finder.ExitRequest!.Kind);
        Assert.AreEqual("a", harness.Accepted);
        Assert.AreEqual(0, harness.Finder.ExitRequest.ExitCode);
    }

    [TestMethod]
    public async Task Accept_NothingMatched_PrintsNothingAndExitsOne()
    {
        // fzf: "zzz" then Enter prints nothing, exit 1; with --print-query it prints zzz, exit 1.
        SelectionHarness harness = new("a|b|c");
        harness.Editor.ChangeQuery("zzz");
        harness.Show(string.Empty);

        await harness.Run("accept");

        Assert.AreEqual(FzfExitKind.NoMatch, harness.Finder.ExitRequest!.Kind);
        Assert.AreEqual(string.Empty, harness.Accepted);
        Assert.AreEqual(1, harness.Finder.ExitRequest.ExitCode);
        CollectionAssert.AreEqual(new[] { "zzz" }, harness.Finder.ExitRequest.LinesBeforeItems(printQuery: true, expectsKeys: false).ToArray());
    }

    [TestMethod]
    public async Task Accept_OnAnEmptyList_ExitsOne()
    {
        // fzf: empty input, Enter: nothing printed, exit 1.
        SelectionHarness harness = new(string.Empty);

        await harness.Run("accept");

        Assert.AreEqual(1, harness.Finder.ExitRequest!.ExitCode);
        Assert.AreEqual(string.Empty, harness.Accepted);
    }

    [TestMethod]
    public async Task Accept_WithMarks_PrintsTheMarksInMarkingOrder_NotTheItemUnderTheCursor()
    {
        // fzf -m: Tab, ctrl-x toggle-all, Enter prints b c; the cursor is on a.
        SelectionHarness harness = new("a|b|c", multi: int.MaxValue);
        harness.Selection.SetCursor(2);
        await harness.Run("toggle");
        harness.Selection.SetCursor(1);
        await harness.Run("toggle");
        harness.Selection.SetCursor(0);

        await harness.Run("accept");

        Assert.AreEqual("c|b", harness.Accepted);
        Assert.AreEqual(0, harness.Finder.ExitRequest!.ExitCode);
    }

    [TestMethod]
    public async Task Accept_KeepsTheQuery_ForPrintQuery()
    {
        // fzf --print-query: "b" then Enter prints b then b.
        SelectionHarness harness = new("a|b|c");
        harness.Editor.ChangeQuery("b");
        harness.Show("b");

        await harness.Run("accept");

        Assert.AreEqual("b", harness.Finder.ExitRequest!.Query);
        Assert.AreEqual("b", harness.Accepted);
    }

    [TestMethod]
    public async Task AcceptThenUp_StopsBeforeUp()
    {
        // fzf --bind ctrl-x:accept+up: ctrl-x prints a.
        SelectionHarness harness = new("a|b|c", 0, "--bind=ctrl-x:accept+up");

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.Press("ctrl-x"));

        Assert.AreEqual("a", harness.Accepted);
        Assert.AreEqual("a", harness.Current);
    }

    [TestMethod]
    public async Task AcceptNonEmpty_NothingMatched_DoesNothingAndTheListGoesOn()
    {
        // fzf --bind enter:accept-non-empty: "zzz", Enter stays; Esc then exits 130.
        SelectionHarness harness = new("a|b|c");
        harness.Show(string.Empty);

        Assert.AreEqual(FzfActionResult.Continue, await harness.Run("accept-non-empty"));

        Assert.IsEmpty(harness.Finder.ExitRequests);
    }

    [TestMethod]
    public async Task AcceptNonEmpty_WithAMatch_Accepts()
    {
        SelectionHarness harness = new("a|b|c");
        harness.Show("b");

        Assert.AreEqual(FzfActionResult.Stop, await harness.Run("accept-non-empty"));

        Assert.AreEqual("b", harness.Accepted);
    }

    [TestMethod]
    public async Task AcceptNonEmpty_WithMarksTheQueryHides_AcceptsTheMarks()
    {
        SelectionHarness harness = new("a|b|c", multi: int.MaxValue);
        await harness.Run("toggle");
        harness.Show(string.Empty);

        Assert.AreEqual(FzfActionResult.Stop, await harness.Run("accept-non-empty"));

        Assert.AreEqual("a", harness.Accepted);
    }

    [TestMethod]
    public async Task AcceptNonEmpty_OnEmptyInputReadToTheEnd_ExitsOne()
    {
        // fzf --bind enter:accept-non-empty on empty input: Enter exits 1.
        SelectionHarness harness = new(string.Empty);

        Assert.AreEqual(FzfActionResult.Stop, await harness.Run("accept-non-empty"));

        Assert.AreEqual(1, harness.Finder.ExitRequest!.ExitCode);
    }

    [TestMethod]
    public async Task AcceptNonEmpty_OnEmptyInputStillReading_DoesNothing()
    {
        SelectionHarness harness = new(string.Empty);
        harness.Finder.IsReading = true;

        Assert.AreEqual(FzfActionResult.Continue, await harness.Run("accept-non-empty"));

        Assert.IsEmpty(harness.Finder.ExitRequests);
    }

    [TestMethod]
    public async Task AcceptNonEmpty_WithItemsTheQueryHidesWhenReadingEnded_DoesNothing()
    {
        SelectionHarness harness = new("a|b|c");
        harness.Show(string.Empty);

        Assert.AreEqual(FzfActionResult.Continue, await harness.Run("accept-non-empty"));
    }

    [TestMethod]
    public async Task AcceptOrPrintQuery_NothingMatched_PrintsTheQueryAloneAndExitsZero()
    {
        // fzf --bind enter:accept-or-print-query: "zzz", Enter prints zzz, exit 0; with --expect=ctrl-x --print-query
        // it still prints zzz alone.
        SelectionHarness harness = new("a|b|c");
        harness.Editor.ChangeQuery("zzz");
        harness.Show(string.Empty);

        Assert.AreEqual(FzfActionResult.Stop, await harness.Run("accept-or-print-query"));

        FzfExitRequest request = harness.Finder.ExitRequest!;
        Assert.AreEqual(FzfExitKind.PrintQuery, request.Kind);
        Assert.AreEqual(0, request.ExitCode);
        Assert.IsEmpty(request.Items);
        CollectionAssert.AreEqual(new[] { "zzz" }, request.LinesBeforeItems(printQuery: true, expectsKeys: true).ToArray());
        CollectionAssert.AreEqual(new[] { "zzz" }, request.LinesBeforeItems(printQuery: false, expectsKeys: false).ToArray());
    }

    [TestMethod]
    public async Task AcceptOrPrintQuery_WithAMatch_Accepts()
    {
        // fzf --bind enter:accept-or-print-query: "b", Enter prints b.
        SelectionHarness harness = new("a|b|c");
        harness.Editor.ChangeQuery("b");
        harness.Show("b");

        await harness.Run("accept-or-print-query");

        Assert.AreEqual(FzfExitKind.Accepted, harness.Finder.ExitRequest!.Kind);
        Assert.AreEqual("b", harness.Accepted);
    }

    [TestMethod]
    public async Task AcceptOrPrintQuery_WithMarksTheQueryHides_AcceptsTheMarks()
    {
        // fzf -m --bind enter:accept-or-print-query: Tab, "zzz", Enter prints a.
        SelectionHarness harness = new("a|b|c", multi: int.MaxValue);
        await harness.Run("toggle");
        harness.Editor.ChangeQuery("zzz");
        harness.Show(string.Empty);

        await harness.Run("accept-or-print-query");

        Assert.AreEqual("a", harness.Accepted);
        Assert.AreEqual(0, harness.Finder.ExitRequest!.ExitCode);
    }
}
