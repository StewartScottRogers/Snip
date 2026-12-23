using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// The actions fzf 0.76.0 holds back during a tracked reload and while the input section is hidden. Measured on the
/// pinned fzf 0.76.0 (Linux, WSL, under <c>tmux</c>, 2026-12-21), logging with <c>execute-silent</c>. During
/// <c>ctrl-r:reload(sleep 3; ...)</c> under <c>--id-nth=1 --track --print-query</c>:
/// <list type="bullet">
/// <item>ctrl-k, a typed <c>z</c> and a bound <c>execute-silent(x)+trigger(ctrl-y)</c> do nothing, and neither does <c>track-current</c>.</item>
/// <item>Escape does not end fzf, and the next key runs; a second Escape exits 130.</item>
/// <item><c>cancel</c> with the query <c>b</c> keeps the query, and the next key runs.</item>
/// <item><c>toggle-track</c>, <c>toggle-track-current</c> and <c>untrack-current</c> run, and the next key runs.</item>
/// <item><c>execute-silent(x)+abort+execute-silent(y)</c> logs only <c>y</c>, and fzf stays.</item>
/// <item><c>bg-transform</c> started before the reload runs its output's actions, <c>trigger</c> included; <c>abort</c> among them exits 130.</item>
/// <item>An <c>--expect</c> key still ends fzf.</item>
/// </list>
/// With the input section hidden:
/// <list type="bullet">
/// <item><c>--no-input --query=a</c>: <c>change-query(b)</c>, then a typed <c>z</c>, prints the query <c>a</c> and raises no <c>change</c>.</item>
/// <item><c>show-input+change-query(b)+hide-input</c> prints <c>b</c> and raises <c>change</c>; run through <c>trigger</c> it prints <c>a</c>.</item>
/// <item><c>hide-input+put(z)+show-input+put(y)</c> prints <c>y</c>.</item>
/// <item>Backspace on an empty hidden query raises no <c>backward-eof</c>, and neither does <c>backward-delete-char+hide-input</c>.</item>
/// <item>A <c>bg-transform</c> whose output is <c>change-query(b)</c> leaves a hidden <c>a</c>, and raises <c>change</c> when shown.</item>
/// </list>
/// </summary>
[TestClass]
public sealed class FzfActionGatingTests
{
    [TestMethod]
    [DataRow("ctrl-k")]
    [DataRow("z")]
    [DataRow("ctrl-x")]
    public async Task TrackBlocked_AnOrdinaryAction_IsSkipped(string key)
    {
        DispatchHarness harness = new("--bind", "ctrl-x:execute-silent(x)+trigger(ctrl-y)+track-current", "--bind", "ctrl-y:execute-silent(y)");
        harness.State.IsTrackBlocked = true;

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press(key));

        Assert.IsEmpty(harness.Log);
        Assert.AreEqual(string.Empty, harness.State.Query);
        Assert.IsTrue(harness.State.IsTrackBlocked);
    }

    [TestMethod]
    [DataRow("abort")]
    [DataRow("cancel")]
    public async Task TrackBlocked_AbortOrCancel_UnblocksWithoutEndingTheFinder_AndTheRestOfTheListRuns(string action)
    {
        DispatchHarness harness = new("--bind", $"ctrl-x:execute-silent(x)+{action}+execute-silent(y)");
        harness.State.IsTrackBlocked = true;

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press("ctrl-x"));

        Assert.AreEqual("execute-silent(y)", harness.LogText);
        Assert.IsFalse(harness.State.IsTrackBlocked);
        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.Press("ctrl-x"));
    }

    [TestMethod]
    [DataRow("toggle-track")]
    [DataRow("toggle-track-current")]
    [DataRow("untrack-current")]
    public async Task TrackBlocked_AnActionThatStopsTracking_Runs(string action)
    {
        DispatchHarness harness = new("--bind", $"ctrl-x:{action}");
        harness.State.IsTrackBlocked = true;

        await harness.Press("ctrl-x");

        Assert.AreEqual(action, harness.LogText);
    }

    [TestMethod]
    public async Task TrackBlocked_AnExpectedKey_StillEndsTheRound()
    {
        DispatchHarness harness = new("--expect=ctrl-e");
        harness.State.IsTrackBlocked = true;

        Assert.AreEqual(FzfDispatchOutcome.ExpectedKey, await harness.Press("ctrl-e"));
    }

    [TestMethod]
    public async Task TrackBlocked_ABackgroundResult_Runs_ButTheChangeItRaisesIsSkipped()
    {
        DispatchHarness harness = new("--bind", "ctrl-y:execute-silent(y)", "--bind", "change:execute-silent(changed)");
        harness.State.IsTrackBlocked = true;

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.FinishInBackground("change-query", "b"));
        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.FinishInBackground("trigger", "ctrl-y"));
        await harness.Press("ctrl-k");

        Assert.AreEqual("change-query(b)|trigger(ctrl-y)|execute-silent(y)", harness.LogText);
    }

    [TestMethod]
    public async Task TrackBlocked_ABackgroundAbort_EndsTheFinder()
    {
        DispatchHarness harness = new();
        harness.State.IsTrackBlocked = true;

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.FinishInBackground("abort", null));
    }

    [TestMethod]
    public async Task InputHidden_ATypedCharacter_LeavesTheQuery_AndRaisesNoChange()
    {
        DispatchHarness harness = new("--bind", "change:execute-silent(changed)");
        harness.State.Query = "a";
        harness.State.IsInputHidden = true;

        await harness.Press("z");

        Assert.AreEqual("a", harness.State.Query);
        Assert.AreEqual("put(z)", harness.LogText);
    }

    [TestMethod]
    [DataRow("ctrl-x", "b")]
    [DataRow("ctrl-t", "a")]
    public async Task InputHidden_ShowInputBeforeAChange_KeepsIt_UnlessTheListWasTriggered(string key, string expected)
    {
        DispatchHarness harness = new("--bind", "ctrl-x:show-input+change-query(b)+hide-input", "--bind", "ctrl-t:trigger(ctrl-x)");
        harness.State.Query = "a";
        harness.State.IsInputHidden = true;

        await harness.Press(key);

        Assert.AreEqual(expected, harness.State.Query);
    }

    [TestMethod]
    public async Task InputHidden_PartOfAList_UndoesOnlyTheChangesMadeMeanwhile()
    {
        DispatchHarness harness = new("--bind", "ctrl-x:hide-input+put(z)+show-input+put(y)");

        await harness.Press("ctrl-x");

        Assert.AreEqual("y", harness.State.Query);
    }

    [TestMethod]
    [DataRow("ctrl-x:hide-input+backward-delete-char/eof")]
    [DataRow("ctrl-x:backward-delete-char/eof+hide-input")]
    public async Task InputHidden_BackwardEof_IsNotRaised(string binding)
    {
        DispatchHarness harness = new("--bind", binding, "--bind", "backward-eof:execute-silent(eof)");

        await harness.Press("ctrl-x");

        Assert.IsFalse(harness.Log.Contains("execute-silent(eof)"));
    }

    [TestMethod]
    [DataRow(true, "a", "")]
    [DataRow(false, "b", "execute-silent(changed)")]
    public async Task BackgroundResult_ThatChangesTheQueryItself_IsUndoneWhenHidden_AndRaisesChangeWhenShown(bool isHidden, string expectedQuery, string expectedLog)
    {
        DispatchHarness harness = new("--bind", "change:execute-silent(changed)");
        harness.State.Query = "a";
        harness.State.IsInputHidden = isHidden;

        await harness.Dispatcher.DispatchBackgroundResultAsync(
            _ =>
            {
                harness.State.Query = "b";
                return ValueTask.FromResult(FzfActionResult.Continue);
            },
            CancellationToken.None);

        Assert.AreEqual(expectedQuery, harness.State.Query);
        Assert.AreEqual(expectedLog, harness.LogText);
    }

    [TestMethod]
    public void DispatchState_WithOnlyAQueryAndMarks_HoldsNothingBack()
    {
        IFzfDispatchState state = new QueryAndMarksState();

        state.UnblockTrack();
        state.RestoreQuery("other");
        state.TruncateQuery();

        Assert.IsFalse(state.IsTrackBlocked);
        Assert.IsFalse(state.IsInputHidden);
        Assert.IsFalse(state.IsSearchPending);
        Assert.AreEqual("query", state.Query);
    }

    [TestMethod]
    public void DispatchBackgroundResult_OfNull_Throws()
    {
        DispatchHarness harness = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => { _ = harness.Dispatcher.DispatchBackgroundResultAsync(null!, CancellationToken.None); });
    }

    private sealed class QueryAndMarksState : IFzfDispatchState
    {
        public string Query => "query";

        public long MarksVersion => 0;
    }
}
