using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// fzf's <c>wait</c>, which the dispatcher runs itself. Measured on the pinned fzf 0.76.0 (Linux, WSL, under
/// <c>tmux</c>, 2026-12-21) over <c>a x</c>, <c>b y</c>, <c>c z</c>, logging the query and match count with
/// <c>execute-silent</c>; RELOAD is <c>reload(sleep 2; printf 'b1\nb2\n')</c>:
/// <list type="bullet">
/// <item><c>wait+X</c> with no search running runs X at once.</item>
/// <item><c>change-query(b)+X+wait+Y</c> logs X over 3 matches and Y over 1; a bound <c>change</c> is dropped.</item>
/// <item><c>change-query(b)+change-query()+wait+X</c>, and <c>change-query(b)+wait+X</c> under <c>--no-input</c>, run X at once over 3 matches.</item>
/// <item><c>change-query(b)+trigger(f2)+Y</c> with <c>f2:wait+X</c> runs both at once over 3 matches: the triggered list changed no query itself.</item>
/// <item><c>change:wait+X</c> logs X over the matches of the typed character.</item>
/// <item>During <c>RELOAD+wait+X</c> a bound key, a typed <c>z</c> and an <c>--expect</c> key do nothing; X logs over the 2 new items, and then keys work.</item>
/// <item>Escape or <c>cancel</c> during it ends only the wait: the query stays, the next key runs at once and X never runs. The next Escape exits 130.</item>
/// <item>A key bound to <c>X+abort+Y</c> pressed during it logs only Y; one bound to <c>wait+abort</c> leaves the wait going on.</item>
/// <item><c>RELOAD</c>, then a key bound to <c>wait+X</c>, runs X over the new items.</item>
/// <item><c>trigger(f2,f3)+OUTER</c> with <c>f2:RELOAD+wait+INNER</c> and <c>f3:THIRD</c> logs INNER, THIRD, OUTER, all over the new items.</item>
/// <item><c>RELOAD+wait+change-query(2)+X</c> logs X, then the bound <c>change</c>.</item>
/// <item><c>change-query(b)+wait+X+change-query(zz)+wait+Y</c> logs X over 1 match and Y over none.</item>
/// <item><c>RELOAD+toggle+wait+X</c> drops the bound <c>multi</c>.</item>
/// <item>The output <c>B+wait+J</c> of a <c>bg-transform</c> started before the wait logs B at once and J after X. Its <c>abort</c> exits 130,
/// and its <c>change-query(b)</c> changes the query without raising <c>change</c>.</item>
/// <item>That output during a reload with no wait going on logs B at once, starts a wait, and J logs over the new items.</item>
/// </list>
/// </summary>
[TestClass]
public sealed class FzfWaitActionTests
{
    private const string ReloadThenWait = "f1:reload(r)+wait+execute-silent(x)";

    [TestMethod]
    [DataRow("f1:wait+execute-silent(x)", "execute-silent(x)")]
    [DataRow("f1:change-query(b)+change-query()+wait+execute-silent(x)", "change-query(b)|change-query()|execute-silent(x)")]
    [DataRow("f1:hide-input+change-query(b)+wait+execute-silent(x)", "hide-input|change-query(b)|execute-silent(x)")]
    [DataRow("f1:change-query(b)+trigger(f2),f2:wait+execute-silent(x)", "change-query(b)|trigger(f2)|execute-silent(x)")]
    public async Task Wait_WithNoSearchDue_DoesNothing(string binding, string expectedLog)
    {
        DispatchHarness harness = new("--bind", binding);

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press("f1"));

        Assert.AreEqual(expectedLog, harness.LogText);
        Assert.IsFalse(harness.Dispatcher.IsWaitingForSearch);
    }

    [TestMethod]
    public async Task Wait_AfterAQueryChange_RunsTheRestOnlyOnceTheSearchIsOver()
    {
        DispatchHarness harness = new("--bind", "f1:change-query(b)+execute-silent(x)+wait+execute-silent(y),change:execute-silent(changed)");

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press("f1"));
        Assert.AreEqual("change-query(b)|execute-silent(x)", harness.LogText);
        Assert.IsTrue(harness.Dispatcher.IsWaitingForSearch);

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.FinishSearch());
        Assert.AreEqual("change-query(b)|execute-silent(x)|execute-silent(y)", harness.LogText);
        Assert.IsFalse(harness.Dispatcher.IsWaitingForSearch);
    }

    [TestMethod]
    public async Task Wait_BoundToChange_WaitsForTheSearchOfTheTypedCharacter()
    {
        DispatchHarness harness = new("--bind", "change:wait+execute-silent(x)");

        await harness.Press("b");
        Assert.AreEqual("put(b)", harness.LogText);

        await harness.FinishSearch();
        Assert.AreEqual("put(b)|execute-silent(x)", harness.LogText);

        Assert.AreEqual(FzfActionResult.Continue, await harness.Dispatcher.RunAsync(harness.Dispatcher.Keymap.ActionsFor(FzfTriggerEvents.Change), CancellationToken.None));
        Assert.AreEqual("put(b)|execute-silent(x)|execute-silent(x)", harness.LogText);
    }

    [TestMethod]
    public async Task Wait_DuringASearchAnEarlierKeyStarted_HoldsBackTheRest()
    {
        DispatchHarness harness = new("--bind", "f1:reload(r),f2:wait+execute-silent(x)");

        await harness.Press("f1");
        await harness.Press("f2");
        Assert.AreEqual("reload(r)", harness.LogText);

        await harness.FinishSearch();
        Assert.AreEqual("reload(r)|execute-silent(x)", harness.LogText);
    }

    [TestMethod]
    [DataRow("f2")]
    [DataRow("z")]
    [DataRow("f3")]
    [DataRow("ctrl-e")]
    public async Task Waiting_AKey_IsDropped_AndKeysWorkAgainAfterwards(string key)
    {
        DispatchHarness harness = new("--expect=ctrl-e", "--bind", ReloadThenWait, "--bind", "f2:execute-silent(k),f3:wait+abort");
        await harness.Press("f1");

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press(key));

        Assert.AreEqual("reload(r)", harness.LogText);
        Assert.IsTrue(harness.Dispatcher.IsWaitingForSearch);
        await harness.FinishSearch();
        await harness.Press("f2");
        Assert.AreEqual("reload(r)|execute-silent(x)|execute-silent(k)", harness.LogText);
        Assert.AreEqual(FzfDispatchOutcome.ExpectedKey, await harness.Press("ctrl-e"));
    }

    [TestMethod]
    [DataRow("abort")]
    [DataRow("cancel")]
    public async Task Waiting_AbortOrCancel_EndsOnlyTheWait_AndDiscardsTheActionsHeldBack(string action)
    {
        DispatchHarness harness = new("--bind", ReloadThenWait, "--bind", $"f2:execute-silent(k)+{action}+execute-silent(y)");
        await harness.Press("f1");

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press("f2"));

        Assert.IsFalse(harness.Dispatcher.IsWaitingForSearch);
        Assert.AreEqual("reload(r)|execute-silent(y)", harness.LogText);
        await harness.FinishSearch();
        Assert.AreEqual("reload(r)|execute-silent(y)", harness.LogText);
        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.Press("f2"));
    }

    // From the order of the two checks in fzf's doAction; not measured.
    [TestMethod]
    public async Task Waiting_AbortDuringATrackedReloadToo_EndsTheWaitFirst()
    {
        DispatchHarness harness = new("--bind", ReloadThenWait);
        await harness.Press("f1");
        harness.State.IsTrackBlocked = true;

        await harness.Press("esc");
        Assert.IsFalse(harness.Dispatcher.IsWaitingForSearch);
        Assert.IsTrue(harness.State.IsTrackBlocked);

        await harness.Press("esc");
        Assert.IsFalse(harness.State.IsTrackBlocked);
    }

    [TestMethod]
    public async Task Wait_InATriggeredList_HoldsBackTheLaterTriggersAndTheOuterList()
    {
        DispatchHarness harness = new("--bind", "f1:trigger(f2,f3)+execute-silent(outer),f2:reload(r)+wait+execute-silent(inner),f3:execute-silent(third)");

        await harness.Press("f1");
        Assert.AreEqual("trigger(f2,f3)|reload(r)", harness.LogText);

        await harness.FinishSearch();
        Assert.AreEqual("trigger(f2,f3)|reload(r)|execute-silent(inner)|execute-silent(third)|execute-silent(outer)", harness.LogText);
    }

    [TestMethod]
    public async Task HeldBackActions_ThatChangeTheQuery_RaiseChange()
    {
        DispatchHarness harness = new("--bind", "f1:reload(r)+wait+change-query(2)+execute-silent(x),change:execute-silent(changed)");

        await harness.Press("f1");
        await harness.FinishSearch();

        Assert.AreEqual("reload(r)|change-query(2)|execute-silent(x)|execute-silent(changed)", harness.LogText);
    }

    [TestMethod]
    public async Task HeldBackActions_CanWaitAgain()
    {
        DispatchHarness harness = new("--bind", "f1:change-query(b)+wait+execute-silent(x)+change-query(zz)+wait+execute-silent(y)");

        await harness.Press("f1");
        await harness.FinishSearch();
        Assert.AreEqual("change-query(b)|execute-silent(x)|change-query(zz)", harness.LogText);

        await harness.FinishSearch();
        Assert.AreEqual("change-query(b)|execute-silent(x)|change-query(zz)|execute-silent(y)", harness.LogText);
    }

    [TestMethod]
    public async Task HeldBackActions_ThatEndTheFinder_StopTheRound()
    {
        DispatchHarness harness = new("--bind", "f1:reload(r)+wait+accept+execute-silent(x)");
        await harness.Press("f1");

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.FinishSearch());

        Assert.AreEqual("reload(r)|accept", harness.LogText);
    }

    // From fzf's main loop, which runs the pending actions before the event that woke it; not measured.
    [TestMethod]
    public async Task HeldBackActions_WithAKeyRightAfterTheSearch_RunBeforeTheKey_AndOnlyOnce()
    {
        DispatchHarness harness = new("--bind", ReloadThenWait, "--bind", "f2:execute-silent(k)");
        await harness.Press("f1");
        harness.State.IsSearchPending = false;

        Assert.IsTrue(harness.Dispatcher.ReportSearchFinished());
        await harness.Press("f2");
        await harness.Dispatcher.DispatchHeldBackActionsAsync(CancellationToken.None);

        Assert.AreEqual("reload(r)|execute-silent(x)|execute-silent(k)", harness.LogText);
        Assert.IsFalse(harness.Dispatcher.ReportSearchFinished());
    }

    [TestMethod]
    public async Task Waiting_AMarkChangedBeforeTheWait_RaisesNoMulti()
    {
        DispatchHarness harness = new("--bind", "f1:reload(r)+toggle+wait+execute-silent(x),multi:execute-silent(m)");

        await harness.Press("f1");
        await harness.FinishSearch();

        Assert.AreEqual("reload(r)|toggle|execute-silent(x)", harness.LogText);
    }

    [TestMethod]
    public async Task Waiting_ABackgroundResult_Runs_AndItsOwnWaitJoins()
    {
        DispatchHarness harness = new("--bind", ReloadThenWait, "--bind", "f2:execute-silent(b)+wait+execute-silent(j),change:execute-silent(changed)");
        await harness.Press("f1");

        await harness.FinishInBackground("trigger", "f2");
        await harness.FinishInBackground("change-query", "b");
        Assert.AreEqual("reload(r)|trigger(f2)|execute-silent(b)|change-query(b)", harness.LogText);

        await harness.FinishSearch();
        Assert.AreEqual("reload(r)|trigger(f2)|execute-silent(b)|change-query(b)|execute-silent(x)|execute-silent(j)", harness.LogText);
    }

    [TestMethod]
    public async Task Waiting_ABackgroundAbort_EndsTheFinder()
    {
        DispatchHarness harness = new("--bind", ReloadThenWait);
        await harness.Press("f1");

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.FinishInBackground("abort", null));
    }

    [TestMethod]
    public async Task ABackgroundResult_ThatWaitsDuringASearch_StartsAWait()
    {
        DispatchHarness harness = new("--bind", "f1:reload(r),f2:execute-silent(b)+wait+execute-silent(j)");
        await harness.Press("f1");

        await harness.FinishInBackground("trigger", "f2");
        await harness.Press("f1");
        Assert.AreEqual("reload(r)|trigger(f2)|execute-silent(b)", harness.LogText);

        await harness.FinishSearch();
        Assert.AreEqual("reload(r)|trigger(f2)|execute-silent(b)|execute-silent(j)", harness.LogText);
    }

    [TestMethod]
    public async Task Wait_OverTheBuiltInRegistry_IsAccepted()
    {
        FzfActionContext context = new();
        FakeDispatchState state = new();
        context.Provide<IFzfDispatchState>(state);
        FzfActionDispatcher dispatcher = new(KeymapFixture.Build("--bind", "f1:wait"), FzfActionRegistry.BuiltIn(), context);

        Assert.AreEqual(FzfDispatchOutcome.Completed, await dispatcher.DispatchAsync(FzfBindingTrigger.Key("f1"), CancellationToken.None));
        Assert.IsFalse(dispatcher.IsWaitingForSearch);

        state.IsSearchPending = true;
        Assert.AreEqual(FzfDispatchOutcome.Completed, await dispatcher.DispatchAsync(FzfBindingTrigger.Key("f1"), CancellationToken.None));
        Assert.IsTrue(dispatcher.IsWaitingForSearch);
        Assert.IsFalse(dispatcher.ReportSearchFinished());
    }

}
