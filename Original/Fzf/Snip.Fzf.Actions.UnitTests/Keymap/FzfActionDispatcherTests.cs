using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// One round of fzf 0.76.0's event loop. Measured on the pinned fzf 0.76.0 (Linux, WSL, under <c>script</c>, input
/// <c>a</c>, <c>b</c>, <c>c</c>, 2026-12-18), logging with <c>execute-silent</c>:
/// <list type="bullet">
/// <item><c>--bind ctrl-x:up+up+accept</c> then <c>ctrl-x</c> prints <c>c</c>: a chain runs in order.</item>
/// <item><c>--expect=ctrl-x --bind ctrl-x:up</c> then <c>ctrl-x</c> prints <c>ctrl-x</c> and <c>a</c>: an expected key wins over its binding and over a default.</item>
/// <item>start, load, result, focus and change bound, typing <c>b</c>, Backspace, Enter, logs <c>start|load|result:|focus:a|change:b|result:b|focus:b|change:|result:|focus:a</c>: <c>start</c> once, <c>change</c> once per query change.</item>
/// <item><c>--bind 'change:execute-silent(echo {q})+change-query(b)'</c>, typing <c>a</c>, logs <c>a</c> once and prints <c>b</c>: a change made by a change action raises no second <c>change</c>.</item>
/// <item><c>ctrl-x:execute-silent(echo x)+trigger(ctrl-y)</c> with <c>ctrl-y:execute-silent(echo y)+up+trigger(ctrl-x)</c> logs <c>x|y|x</c> and prints <c>b</c>; <c>ctrl-x:execute-silent(echo x)+up+trigger(ctrl-x)</c> logs <c>x|x</c> and prints <c>c</c>.</item>
/// <item><c>--bind backward-eof:abort</c> then Backspace on an empty query exits 130.</item>
/// </list>
/// </summary>
[TestClass]
public sealed class FzfActionDispatcherTests
{
    [TestMethod]
    public async Task Dispatch_RunsAPlusChainInOrder_UntilAnActionStops()
    {
        DispatchHarness harness = new("--bind", "ctrl-x:execute-silent(1)+up+accept+execute-silent(never)");

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.Press("ctrl-x"));
        Assert.AreEqual("execute-silent(1)|up|accept", harness.LogText);
    }

    [TestMethod]
    public async Task Dispatch_OfADefaultKey_RunsItsDefault()
    {
        DispatchHarness harness = new();

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press("ctrl-k"));
        Assert.AreEqual("up", harness.LogText);
    }

    [TestMethod]
    public async Task Dispatch_OfAnExpectedKey_RunsNothing_EvenWhenBound()
    {
        DispatchHarness harness = new("--expect=ctrl-x,ctrl-k", "--bind", "ctrl-x:up");

        Assert.AreEqual(FzfDispatchOutcome.ExpectedKey, await harness.Press("ctrl-x"));
        Assert.AreEqual(FzfDispatchOutcome.ExpectedKey, await harness.Press("ctrl-k"));
        Assert.IsEmpty(harness.Log);
    }

    [TestMethod]
    public async Task Dispatch_OfAnUnboundCharacter_TypesIt_AndRaisesChange()
    {
        DispatchHarness harness = new("--bind", "change:execute-silent(changed)");

        await harness.Press("x");
        await harness.Press("space");

        Assert.AreEqual("x ", harness.State.Query);
        Assert.AreEqual("put(x)|execute-silent(changed)|put( )|execute-silent(changed)", harness.LogText);
    }

    // fzf 0.76.0 cuts the query after the round's actions and before it compares it; what change's own actions add stays.
    [TestMethod]
    [DataRow("a", "change:execute-silent(changed)", "ab", "put(bc)|execute-silent(changed)")]
    [DataRow("ab", "change:execute-silent(changed)", "ab", "put(bc)")]
    [DataRow("abc", "change:execute-silent(changed)", "ab", "put(bc)|execute-silent(changed)")]
    [DataRow("a", "change:put(!)", "ab!", "put(bc)|put(!)")]
    public async Task Dispatch_LeavingALongQuery_CutsItBeforeChangeIsRaised(string query, string changeBinding, string expectedQuery, string expectedLog)
    {
        DispatchHarness harness = new("--bind", "ctrl-x:put(bc)", "--bind", changeBinding);
        harness.State.Query = query;
        harness.State.MostCharacters = 2;

        await harness.Press("ctrl-x");

        Assert.AreEqual(expectedQuery, harness.State.Query);
        Assert.AreEqual(expectedLog, harness.LogText);
    }

    [TestMethod]
    public async Task Dispatch_OfACharacterBoundToNothing_StillTypesIt()
    {
        DispatchHarness harness = new("--bind", "x:");

        await harness.Press("x");

        Assert.AreEqual("x", harness.State.Query);
    }

    [TestMethod]
    public async Task Dispatch_OfAnUnboundNamedKey_DoesNothing()
    {
        DispatchHarness harness = new();

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press("f5"));
        Assert.IsEmpty(harness.Log);
    }

    [TestMethod]
    public async Task Events_StartOnce_ChangeOncePerQueryChange()
    {
        DispatchHarness harness = new(
            "--bind", "start:execute-silent(start)", "--bind", "load:execute-silent(load)",
            "--bind", "change:execute-silent(change)", "--bind", "ctrl-x:up");

        await harness.Dispatcher.DispatchAsync([FzfTriggerEvents.Start, FzfTriggerEvents.Load], CancellationToken.None);
        await harness.Press("b");
        await harness.Press("ctrl-x");
        await harness.Press("c");

        Assert.AreEqual("execute-silent(start)|execute-silent(load)|put(b)|execute-silent(change)|up|put(c)|execute-silent(change)", harness.LogText);
    }

    [TestMethod]
    public async Task Events_AChangeMadeByAChangeAction_RaisesNoSecondChange()
    {
        DispatchHarness harness = new("--bind", "change:execute-silent(change)+change-query(b)");

        await harness.Press("a");

        Assert.AreEqual("b", harness.State.Query);
        Assert.AreEqual("put(a)|execute-silent(change)|change-query(b)", harness.LogText);
    }

    [TestMethod]
    public async Task Events_BackwardEof_FollowsTheActionThatAskedForIt_ThenMulti()
    {
        DispatchHarness harness = new(
            "--bind", "ctrl-x:backward-delete-char/eof+toggle", "--bind", "backward-eof:execute-silent(eof)", "--bind", "multi:execute-silent(multi)");

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press("ctrl-x"));
        await harness.Press("ctrl-k");

        Assert.AreEqual("backward-delete-char/eof|toggle|execute-silent(eof)|execute-silent(multi)|up", harness.LogText);
    }

    [TestMethod]
    [DataRow("change:abort")]
    [DataRow("backward-eof:abort")]
    [DataRow("multi:abort")]
    public async Task Events_ThatStop_EndTheRound(string binding)
    {
        DispatchHarness harness = new("--bind", "ctrl-x:put(a)+backward-delete-char/eof+toggle", "--bind", binding, "--bind", "multi:+execute-silent(never)");

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.Press("ctrl-x"));
        Assert.AreEqual("put(a)|backward-delete-char/eof|toggle|abort", harness.LogText);
    }

    [TestMethod]
    public async Task Trigger_OfTwoKeysThatTriggerEachOther_RunsEachOnce()
    {
        DispatchHarness harness = new(
            "--bind", "ctrl-x:execute-silent(x)+trigger(ctrl-y)", "--bind", "ctrl-y:execute-silent(y)+up+trigger(ctrl-x)");

        await harness.Press("ctrl-x");

        Assert.AreEqual("execute-silent(x)|trigger(ctrl-y)|execute-silent(y)|up|trigger(ctrl-x)|execute-silent(x)|trigger(ctrl-y)", harness.LogText);
    }

    [TestMethod]
    public async Task Trigger_OfThePressedKeyItself_RunsItOnceMore()
    {
        DispatchHarness harness = new("--bind", "ctrl-x:up+trigger(ctrl-x)");

        await harness.Press("ctrl-x");

        Assert.AreEqual("up|trigger(ctrl-x)|up|trigger(ctrl-x)", harness.LogText);
    }

    [TestMethod]
    public async Task Trigger_OfAnUnboundKey_RunsNothing_AndAfterAStopTheNextKeyRuns()
    {
        DispatchHarness harness = new("--bind", "ctrl-y:abort");

        FzfActionResult result = await harness.Dispatcher.TriggerAsync(
            [FzfBindingTrigger.Key("ctrl-o"), FzfBindingTrigger.Key("ctrl-y"), FzfBindingTrigger.Key("ctrl-k")], CancellationToken.None);

        Assert.AreEqual("abort|up", harness.LogText);
        Assert.AreEqual(FzfActionResult.Stop, result);
    }

    // Measured on fzf 0.76.0 (Linux, under script, --print-query, 2026-12-22): the query printed, then "a x".
    [TestMethod]
    [DataRow("ctrl-x:trigger(f2)+put(n),f2:accept", "")]
    [DataRow("ctrl-x:trigger(f2,f3)+put(n),f2:accept,f3:put(zz)+put(yy)", "zz")]
    [DataRow("ctrl-x:trigger(f2,f3)+put(n),f2:accept,f3:trigger(f4,f5)+put(n),f4:put(a)+put(b),f5:put(c)+put(d)", "ac")]
    [DataRow("ctrl-x:trigger(f2,f3),f2:accept,f3:wait+put(zz)+put(yy)", "zz")]
    public async Task Trigger_OfAListThatEndsTheFinder_LeavesOnlyTheFirstActionOfEachLaterTrigger(string bindings, string expectedQuery)
    {
        DispatchHarness harness = new("--bind", bindings);

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.Press("ctrl-x"));
        Assert.AreEqual(expectedQuery, harness.State.Query);
    }

    // Off Windows ctrl-z stops the list without ending the finder, so the dispatcher goes on to other rounds.
    [TestMethod]
    public async Task Dispatch_AfterARoundThatStopped_RunsTheWholeListAgain()
    {
        DispatchHarness harness = new("--bind", "ctrl-x:accept,ctrl-y:put(a)+put(b)");

        await harness.Press("ctrl-x");

        Assert.AreEqual(FzfDispatchOutcome.Completed, await harness.Press("ctrl-y"));
        Assert.AreEqual("ab", harness.State.Query);
    }

    [TestMethod]
    public async Task Unbind_OfADefault_ChangesWhatDispatchRuns()
    {
        DispatchHarness harness = new();

        harness.Dispatcher.Keymap.Unbind([FzfBindingTrigger.Key("ctrl-k")]);
        await harness.Press("ctrl-k");

        Assert.IsEmpty(harness.Log);
    }

    [TestMethod]
    public async Task Dispatch_OfAnActionWithNoHandler_SaysWhichAction()
    {
        DispatchHarness harness = new("--bind", "ctrl-x:kill-line");

        InvalidOperationException error = await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () => await harness.Press("ctrl-x"));

        Assert.AreEqual("The fzf action 'kill-line' has no handler in Snip.Fzf.Actions.", error.Message);
    }

    [TestMethod]
    public async Task Dispatch_WithoutADispatchState_SaysWhatIsMissing()
    {
        FzfActionDispatcher dispatcher = new(KeymapFixture.Build(), new FzfActionRegistry(), new FzfActionContext());

        InvalidOperationException error = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            async () => await dispatcher.DispatchAsync(FzfBindingTrigger.Key("ctrl-k"), CancellationToken.None));

        StringAssert.Contains(error.Message, nameof(IFzfDispatchState));
    }

    [TestMethod]
    public void Constructor_ProvidesTheKeymapAndItselfInTheContext()
    {
        DispatchHarness harness = new();

        Assert.AreSame(harness.Dispatcher, harness.Context.Get<FzfActionDispatcher>());
        Assert.AreSame(harness.Dispatcher.Keymap, harness.Context.Get<FzfKeymap>());
    }

    [TestMethod]
    public async Task Arguments_AreChecked()
    {
        FzfKeymap keymap = KeymapFixture.Build();
        FzfActionRegistry registry = new();
        FzfActionContext context = new();
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfActionDispatcher(null!, registry, context));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfActionDispatcher(keymap, null!, context));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfActionDispatcher(keymap, registry, null!));

        FzfActionDispatcher dispatcher = new(keymap, registry, context);
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await dispatcher.DispatchAsync((IReadOnlyList<FzfBindingTrigger>)null!, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(async () => await dispatcher.DispatchAsync([], CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await dispatcher.RunAsync(null!, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await dispatcher.TriggerAsync(null!, CancellationToken.None));
    }

    /// <summary>Measured on fzf 0.76.0 (WSL, pseudo-terminal, 2026-12-21) with <c>echo $FZF_ACTION</c>.</summary>
    [TestMethod]
    public async Task LastActionName_NamesTheLastActionThatRanNoCommand()
    {
        DispatchHarness harness = new("--bind", "ctrl-x:up+execute-silent(1),ctrl-y:put(y),ctrl-z:toggle+accept,ctrl-o:backward-delete-char/eof");
        Assert.AreEqual("start", harness.Dispatcher.LastActionName);

        await harness.Press("b");
        Assert.AreEqual("char", harness.Dispatcher.LastActionName);
        await harness.Press("ctrl-x");
        Assert.AreEqual("up", harness.Dispatcher.LastActionName);
        await harness.Press("ctrl-y");
        Assert.AreEqual("put", harness.Dispatcher.LastActionName);
        await harness.Press("ctrl-o");
        Assert.AreEqual("backward-delete-char-eof", harness.Dispatcher.LastActionName);
        await harness.Press("ctrl-z");
        Assert.AreEqual("toggle", harness.Dispatcher.LastActionName);
    }

    [TestMethod]
    [DataRow("transform-prompt")]
    [DataRow("bg-transform")]
    [DataRow("reload")]
    public void ExportedActionName_OfAnActionThatRunsACommand_IsNull(string name) => Assert.IsNull(FzfExportedActionName.Of(name));
}
