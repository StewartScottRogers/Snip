using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// Runs what a key, event or timer is bound to, as one round of fzf 0.76.0's event loop (<c>Loop</c> in
/// <c>src/terminal.go</c>, MIT): the trigger's actions in order, then <c>change</c> if the query changed,
/// <c>backward-eof</c> if an action asked for it, and <c>multi</c> if the marks changed. Creating a dispatcher
/// provides the keymap and the dispatcher itself in the context, so <c>unbind</c>, <c>rebind</c>,
/// <c>toggle-bind</c> and <c>trigger</c> can reach them.
/// </summary>
public sealed class FzfActionDispatcher
{
    private readonly FzfActionRegistry registry;
    private readonly FzfActionContext context;
    private readonly HashSet<FzfBindingTrigger> triggering = [];
    private bool backwardEofRequested;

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

    /// <summary>Runs one round for a single key, event or timer.</summary>
    /// <param name="trigger">The trigger.</param>
    /// <param name="cancellationToken">Cancels the running action.</param>
    /// <returns>How the round ended.</returns>
    public ValueTask<FzfDispatchOutcome> DispatchAsync(FzfBindingTrigger trigger, CancellationToken cancellationToken) =>
        DispatchAsync([trigger], cancellationToken);

    /// <summary>
    /// Runs one round for triggers raised together, as fzf drains its queued events (<c>start</c>, <c>load</c>,
    /// <c>result</c>, <c>focus</c>) into one list of actions. When the last trigger is an <c>--expect</c> key nothing
    /// runs. A character key whose actions are empty types its character with <c>put</c>.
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
        if (Keymap.IsExpected(last))
        {
            return FzfDispatchOutcome.ExpectedKey;
        }

        IFzfDispatchState state = context.Get<IFzfDispatchState>();
        string queryBefore = state.Query;
        long marksBefore = state.MarksVersion;
        triggering.Clear();
        backwardEofRequested = false;
        if (await RunAsync(ActionsOf(triggers, last), cancellationToken) == FzfActionResult.Stop)
        {
            return FzfDispatchOutcome.Stopped;
        }

        return await RaiseFollowingEventsAsync(state, queryBefore, marksBefore, cancellationToken);
    }

    /// <summary>Runs <paramref name="actions"/> in order until one returns <see cref="FzfActionResult.Stop"/>.</summary>
    /// <param name="actions">The actions.</param>
    /// <param name="cancellationToken">Cancels the running action.</param>
    /// <returns><see cref="FzfActionResult.Stop"/> when an action stopped the list.</returns>
    /// <exception cref="InvalidOperationException">An action has no handler in the registry.</exception>
    public async ValueTask<FzfActionResult> RunAsync(IReadOnlyList<FzfBoundAction> actions, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(actions);
        foreach (FzfBoundAction action in actions)
        {
            if (await HandlerOf(action).ExecuteAsync(context, action, cancellationToken) == FzfActionResult.Stop)
            {
                return FzfActionResult.Stop;
            }
        }

        return FzfActionResult.Continue;
    }

    /// <summary>
    /// fzf's <c>trigger(KEYS)</c>: runs the actions bound to each trigger in turn, skipping a trigger whose actions
    /// are already running through <c>trigger</c> in this round, so two bindings that trigger each other run once
    /// each instead of forever. Whether a triggered list stops early does not stop the rest, as in fzf.
    /// </summary>
    /// <param name="triggers">The triggers.</param>
    /// <param name="cancellationToken">Cancels the running action.</param>
    /// <returns>A task that completes when every triggered list has run.</returns>
    public async ValueTask TriggerAsync(IEnumerable<FzfBindingTrigger> triggers, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(triggers);
        foreach (FzfBindingTrigger trigger in triggers)
        {
            if (Keymap.IsBound(trigger) && triggering.Add(trigger))
            {
                await RunAsync(Keymap.ActionsFor(trigger), cancellationToken);
                triggering.Remove(trigger);
            }
        }
    }

    /// <summary>
    /// Asks for <c>backward-eof</c> after this round's actions, as fzf's <c>backward-delete-char/eof</c> and the
    /// backward kill actions do when they run on an empty query.
    /// </summary>
    public void RequestBackwardEof() => backwardEofRequested = true;

    private List<FzfBoundAction> ActionsOf(IReadOnlyList<FzfBindingTrigger> triggers, FzfBindingTrigger last)
    {
        List<FzfBoundAction> actions = [.. triggers.SelectMany(Keymap.ActionsFor)];
        string? typed = FzfKeyTriggers.TypedCharacter(last);
        if (actions.Count == 0 && typed is not null)
        {
            actions.Add(new FzfBoundAction("put", typed, FzfActionArgumentForm.Delimited));
        }

        return actions;
    }

    private async ValueTask<FzfDispatchOutcome> RaiseFollowingEventsAsync(IFzfDispatchState state, string queryBefore, long marksBefore, CancellationToken cancellationToken)
    {
        if (state.Query != queryBefore && await RunAsync(Keymap.ActionsFor(FzfTriggerEvents.Change), cancellationToken) == FzfActionResult.Stop)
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
