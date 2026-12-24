using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// Runs what a key, event or timer is bound to, as one round of fzf 0.76.0's event loop (<c>Loop</c> in
/// <c>src/terminal.go</c>, MIT): the trigger's actions in order, then the cut of a query that is too long,
/// <c>change</c> if the query changed, <c>backward-eof</c> if an action asked for it, and <c>multi</c> if the marks changed. Creating a dispatcher
/// provides the keymap and the dispatcher itself in the context, so <c>unbind</c>, <c>rebind</c>,
/// <c>toggle-bind</c> and <c>trigger</c> can reach them. Every action, a triggered one included, passes the two checks of
/// fzf's <c>doAction</c>: while the cursor waits for its tracked item only the actions that stop tracking run, and while
/// the input section is hidden each action's change to the query is undone. The dispatcher runs <c>wait</c> itself, so it
/// has no handler in the registry: it holds back the rest of its list, and drops every other action, until the finder
/// calls <see cref="ReportSearchFinished"/>.
/// </summary>
public sealed class FzfActionDispatcher
{
    private const string WaitActionName = "wait";

    private static readonly HashSet<string> RunWhileTrackBlocked = ["toggle-track", "toggle-track-current", "untrack-current"];

    private readonly FzfActionRegistry registry;
    private readonly FzfActionContext context;
    private readonly HashSet<FzfBindingTrigger> triggering = [];
    private readonly FzfWait wait = new();
    private bool backwardEofRequested;
    private bool applyingBackgroundResult;
    private bool queryChangedInRound;
    private bool stoppedInRound;
    private FzfBoundAction? typing;

    /// <summary>A dispatcher over <paramref name="keymap"/> and <paramref name="registry"/>.</summary>
    /// <param name="keymap">The keymap; provided in <paramref name="context"/>.</param>
    /// <param name="registry">The actions by name.</param>
    /// <param name="context">The finder's services, which must provide <see cref="IFzfDispatchState"/> before a round runs.</param>
    public FzfActionDispatcher(FzfKeymap keymap, FzfActionRegistry registry, FzfActionContext context)
    {
        ArgumentNullException.ThrowIfNull(keymap);
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(context);
        Keymap = keymap;
        this.registry = registry;
        this.context = context;
        context.Provide(keymap);
        context.Provide(this);
    }

    /// <summary>The keymap the dispatcher reads.</summary>
    public FzfKeymap Keymap { get; }

    /// <summary>
    /// Whether <c>wait</c> is waiting for a search. Meanwhile only <c>abort</c> and <c>cancel</c> do anything, and all they
    /// do is end the wait and discard the actions it held back.
    /// </summary>
    public bool IsWaitingForSearch => wait.IsWaiting;

    /// <summary>
    /// Gets the last action that ran, by the name fzf gives commands as <c>FZF_ACTION</c> and <c>{fzf:action}</c>:
    /// <c>start</c> before any, <c>char</c> for a typed character. Actions that run commands themselves do not count
    /// (measured: <c>toggle-down+execute(...)</c> sees <c>down</c>).
    /// </summary>
    public string LastActionName { get; private set; } = FzfExportedActionName.BeforeAnyAction;

    /// <summary>
    /// Ends the wait of <c>wait</c>, if there is one. The finder calls it for the final result of the last search asked for, not
    /// for that of a search before it (ADR-0325), once the result is in place and <see cref="IFzfDispatchState.IsSearchPending"/> no longer counts
    /// that search. The actions held back run at the start of the next round, whatever raises it.
    /// </summary>
    /// <returns>Whether actions were held back, so the finder must start a round with <see cref="DispatchHeldBackActionsAsync"/> unless another comes first.</returns>
    public bool ReportSearchFinished()
    {
        queryChangedInRound = false;
        return wait.Finish();
    }

    /// <summary>Runs one round of only the actions <c>wait</c> held back; an empty round when an earlier one ran them.</summary>
    /// <param name="cancellationToken">Cancels the running action.</param>
    /// <returns><see cref="FzfDispatchOutcome.Stopped"/> or <see cref="FzfDispatchOutcome.Completed"/>.</returns>
    /// <exception cref="InvalidOperationException">An action has no handler, or the context has no <see cref="IFzfDispatchState"/>.</exception>
    public ValueTask<FzfDispatchOutcome> DispatchHeldBackActionsAsync(CancellationToken cancellationToken) =>
        RunRoundAsync(_ => ValueTask.FromResult(FzfActionResult.Continue), cancellationToken);

    /// <summary>Runs one round for a single key, event or timer.</summary>
    /// <param name="trigger">The trigger.</param>
    /// <param name="cancellationToken">Cancels the running action.</param>
    /// <returns>How the round ended.</returns>
    public ValueTask<FzfDispatchOutcome> DispatchAsync(FzfBindingTrigger trigger, CancellationToken cancellationToken) =>
        DispatchAsync([trigger], cancellationToken);

    /// <summary>
    /// Runs one round for triggers raised together, as fzf drains its queued events (<c>start</c>, <c>load</c>,
    /// <c>result</c>, <c>focus</c>) into one list of actions. When the last trigger is an <c>--expect</c> key nothing
    /// runs, but while <c>wait</c> is waiting that key is dropped like any other. A character key whose actions are empty
    /// types its character with <c>put</c>.
    /// </summary>
    /// <param name="triggers">The triggers, in the order raised; at least one.</param>
    /// <param name="cancellationToken">Cancels the running action.</param>
    /// <returns>How the round ended.</returns>
    /// <exception cref="InvalidOperationException">An action has no handler, or the context has no <see cref="IFzfDispatchState"/>.</exception>
    public async ValueTask<FzfDispatchOutcome> DispatchAsync(IReadOnlyList<FzfBindingTrigger> triggers, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(triggers);
        ArgumentOutOfRangeException.ThrowIfZero(triggers.Count);
        FzfBindingTrigger last = triggers[^1];
        if (!wait.IsWaiting && Keymap.IsExpected(last))
        {
            return FzfDispatchOutcome.ExpectedKey;
        }

        return await RunRoundAsync(_ => RunAsync(ActionsOf(triggers, last), cancellationToken), cancellationToken);
    }

    /// <summary>
    /// Runs one round for the result of a command a <c>bg-transform</c> action started. The actions
    /// <paramref name="apply"/> runs are not held back while the cursor waits for its tracked item or <c>wait</c> waits for
    /// a search, because the command started before the wait; those of the <c>change</c>, <c>backward-eof</c> and
    /// <c>multi</c> that follow are. A <c>wait</c> among them joins the wait already going on.
    /// </summary>
    /// <param name="apply">Puts the result to its target, running any actions through this dispatcher.</param>
    /// <param name="cancellationToken">Cancels the running action.</param>
    /// <returns><see cref="FzfDispatchOutcome.Stopped"/> or <see cref="FzfDispatchOutcome.Completed"/>.</returns>
    /// <exception cref="InvalidOperationException">An action has no handler, or the context has no <see cref="IFzfDispatchState"/>.</exception>
    public ValueTask<FzfDispatchOutcome> DispatchBackgroundResultAsync(Func<CancellationToken, ValueTask<FzfActionResult>> apply, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(apply);
        return RunRoundAsync(state => ApplyBackgroundResultAsync(state, apply, cancellationToken), cancellationToken);
    }

    /// <summary>
    /// Runs <paramref name="actions"/> in order until one returns <see cref="FzfActionResult.Stop"/>, skipping those fzf
    /// skips while the cursor waits for its tracked item or <c>wait</c> waits for a search. Once an action of the round
    /// has returned <see cref="FzfActionResult.Stop"/>, in this list or another, a list ends after its first action other
    /// than a <c>wait</c> with nothing to wait for, as fzf checks only after an action whether the finder is ending. When
    /// <c>wait</c> starts waiting, in this list or in one an action of it ran, the rest of the list is held back until the
    /// search is over.
    /// </summary>
    /// <param name="actions">The actions.</param>
    /// <param name="cancellationToken">Cancels the running action.</param>
    /// <returns><see cref="FzfActionResult.Stop"/> when an action of the round, in this list or another, returned it.</returns>
    /// <exception cref="InvalidOperationException">An action has no handler in the registry, or the context has no <see cref="IFzfDispatchState"/>.</exception>
    public async ValueTask<FzfActionResult> RunAsync(IReadOnlyList<FzfBoundAction> actions, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(actions);
        IFzfDispatchState state = context.Get<IFzfDispatchState>();
        string queryBefore = state.Query;
        for (int index = 0; index < actions.Count; index++)
        {
            bool wasWaiting = wait.IsWaiting;
            if (actions[index].Name == WaitActionName)
            {
                StartWaitingIfSearchIsDue(state, queryBefore);
            }
            else if (await RunUnlessHeldBackAsync(state, actions[index], cancellationToken) == FzfActionResult.Stop)
            {
                stoppedInRound = true;
            }

            if (EndsListByWaiting(actions, index, wasWaiting) || (stoppedInRound && actions[index].Name != WaitActionName))
            {
                break;
            }
        }

        return ResultOfRound();
    }

    /// <summary>
    /// fzf's <c>trigger(KEYS)</c>: runs the actions bound to each trigger in turn, skipping a trigger whose actions
    /// are already running through <c>trigger</c> in this round, so two bindings that trigger each other run once
    /// each instead of forever. After a triggered list that ends the finder, each later trigger still runs its first
    /// action, as in fzf, and the list <c>trigger</c> is in ends. When <c>wait</c> starts waiting in a triggered list, the
    /// lists of the triggers after it are held back too.
    /// </summary>
    /// <param name="triggers">The triggers.</param>
    /// <param name="cancellationToken">Cancels the running action.</param>
    /// <returns><see cref="FzfActionResult.Stop"/> when an action of the round, in a triggered list or before it, returned it.</returns>
    public async ValueTask<FzfActionResult> TriggerAsync(IEnumerable<FzfBindingTrigger> triggers, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(triggers);
        bool wasWaiting = wait.IsWaiting;
        foreach (FzfBindingTrigger trigger in triggers.Where(Keymap.IsBound))
        {
            if (!triggering.Add(trigger))
            {
                continue;
            }

            if (wait.IsWaiting && !wasWaiting)
            {
                wait.HoldBack(Keymap.ActionsFor(trigger));
            }
            else
            {
                await RunAsync(Keymap.ActionsFor(trigger), cancellationToken);
            }

            triggering.Remove(trigger);
        }

        return ResultOfRound();
    }

    /// <summary>
    /// Asks for <c>backward-eof</c> after this round's actions, as fzf's <c>backward-delete-char/eof</c> and the
    /// backward kill actions do when they run on an empty query.
    /// </summary>
    public void RequestBackwardEof() => backwardEofRequested = true;

    private async ValueTask<FzfDispatchOutcome> RunRoundAsync(Func<IFzfDispatchState, ValueTask<FzfActionResult>> run, CancellationToken cancellationToken)
    {
        IFzfDispatchState state = context.Get<IFzfDispatchState>();
        string queryBefore = state.Query;
        long marksBefore = state.MarksVersion;
        triggering.Clear();
        backwardEofRequested = false;
        queryChangedInRound = false;
        stoppedInRound = false;
        if (await RunAsync(wait.TakeDueActions(), cancellationToken) == FzfActionResult.Stop || await run(state) == FzfActionResult.Stop)
        {
            return FzfDispatchOutcome.Stopped;
        }

        state.TruncateQuery();
        return await RaiseFollowingEventsAsync(state, queryBefore, marksBefore, cancellationToken);
    }

    private FzfActionResult ResultOfRound() => stoppedInRound ? FzfActionResult.Stop : FzfActionResult.Continue;

    private async ValueTask<FzfActionResult> ApplyBackgroundResultAsync(IFzfDispatchState state, Func<CancellationToken, ValueTask<FzfActionResult>> apply, CancellationToken cancellationToken)
    {
        applyingBackgroundResult = true;
        try
        {
            return await RunKeepingHiddenQueryAsync(state, () => apply(cancellationToken));
        }
        finally
        {
            applyingBackgroundResult = false;
        }
    }

    private void StartWaitingIfSearchIsDue(IFzfDispatchState state, string queryBefore)
    {
        bool isSearchDue = queryChangedInRound || state.IsSearchPending || state.Query != queryBefore;
        if (isSearchDue && !wait.IsWaiting)
        {
            wait.Start();
        }
    }

    /// <summary>
    /// Whether the list ends at <paramref name="index"/> because <c>wait</c> started waiting there, or because the action
    /// there is a <c>wait</c> during a wait. Holds back the rest of the list, except that a <c>wait</c> from a key
    /// pressed during a wait adds nothing to it: that key is dropped.
    /// </summary>
    private bool EndsListByWaiting(IReadOnlyList<FzfBoundAction> actions, int index, bool wasWaiting)
    {
        if (!wait.IsWaiting || (wasWaiting && actions[index].Name != WaitActionName))
        {
            return false;
        }

        if (!wasWaiting || applyingBackgroundResult)
        {
            wait.HoldBack(actions.Skip(index + 1));
        }

        return true;
    }

    private async ValueTask<FzfActionResult> RunUnlessHeldBackAsync(IFzfDispatchState state, FzfBoundAction action, CancellationToken cancellationToken)
    {
        if (applyingBackgroundResult || !IsHeldBack(state, action))
        {
            return await RunKeepingHiddenQueryAsync(state, () => RunAndNoteAsync(action, cancellationToken));
        }

        if (action.Name is "abort" or "cancel")
        {
            EndOneWait(state);
        }

        return FzfActionResult.Continue;
    }

    private bool IsHeldBack(IFzfDispatchState state, FzfBoundAction action) =>
        wait.IsWaiting || (state.IsTrackBlocked && !RunWhileTrackBlocked.Contains(action.Name));

    // fzf checks its wait action's block first, so with both waits going on the first abort leaves the tracked reload waiting.
    private void EndOneWait(IFzfDispatchState state)
    {
        if (wait.IsWaiting)
        {
            wait.Cancel();
        }
        else
        {
            state.UnblockTrack();
        }
    }

    // fzf restores after each action, not after the list, so show-input+change-query(x)+hide-input changes a hidden query.
    private async ValueTask<FzfActionResult> RunKeepingHiddenQueryAsync(IFzfDispatchState state, Func<ValueTask<FzfActionResult>> run)
    {
        string queryBefore = state.Query;
        FzfActionResult result = await run();
        if (result == FzfActionResult.Continue && state.IsInputHidden)
        {
            state.RestoreQuery(queryBefore);
            backwardEofRequested = false;
        }

        return result;
    }

    // As in fzf's doAction, an action that stopped the list is not noted.
    private async ValueTask<FzfActionResult> RunAndNoteAsync(FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfActionResult result = await HandlerOf(action).ExecuteAsync(context, action, cancellationToken);
        if (result == FzfActionResult.Continue)
        {
            LastActionName = ReferenceEquals(action, typing) ? FzfExportedActionName.TypedCharacter : FzfExportedActionName.Of(action.Name) ?? LastActionName;
        }

        return result;
    }

    private List<FzfBoundAction> ActionsOf(IReadOnlyList<FzfBindingTrigger> triggers, FzfBindingTrigger last)
    {
        List<FzfBoundAction> actions = [.. triggers.SelectMany(Keymap.ActionsFor)];
        string? typed = FzfKeyTriggers.TypedCharacter(last);
        if (actions.Count == 0 && typed is not null)
        {
            typing = new FzfBoundAction("put", typed, FzfActionArgumentForm.Delimited);
            actions.Add(typing);
        }

        return actions;
    }

    private async ValueTask<FzfDispatchOutcome> RaiseFollowingEventsAsync(IFzfDispatchState state, string queryBefore, long marksBefore, CancellationToken cancellationToken)
    {
        queryChangedInRound = state.Query != queryBefore;
        if (queryChangedInRound && await RunAsync(Keymap.ActionsFor(FzfTriggerEvents.Change), cancellationToken) == FzfActionResult.Stop)
        {
            return FzfDispatchOutcome.Stopped;
        }

        if (backwardEofRequested && await RunAsync(Keymap.ActionsFor(FzfTriggerEvents.BackwardEof), cancellationToken) == FzfActionResult.Stop)
        {
            return FzfDispatchOutcome.Stopped;
        }

        if (state.MarksVersion != marksBefore && await RunAsync(Keymap.ActionsFor(FzfTriggerEvents.Multi), cancellationToken) == FzfActionResult.Stop)
        {
            return FzfDispatchOutcome.Stopped;
        }

        return FzfDispatchOutcome.Completed;
    }

    private IFzfAction HandlerOf(FzfBoundAction action) =>
        registry.TryGet(action.Name, out IFzfAction? handler)
            ? handler
            : throw new InvalidOperationException($"The fzf action '{action.Name}' has no handler in Snip.Fzf.Actions.");
}
