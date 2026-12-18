using System.Collections.Frozen;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// fzf 0.76.0's keymap while the finder runs: the default bindings overlaid by <c>--bind</c>, the <c>--expect</c>
/// keys, and the <c>unbind</c>, <c>rebind</c> and <c>toggle-bind</c> operations, translated from
/// <c>postProcessOptions</c> in <c>src/options.go</c> and <c>NewTerminal</c> in <c>src/terminal.go</c> (MIT).
/// </summary>
public sealed class FzfKeymap
{
    private static readonly FrozenSet<string> PreviewWindowActions =
        new[] { "toggle-preview", "show-preview", "hide-preview", "change-preview-window" }.ToFrozenSet(StringComparer.Ordinal);

    private readonly Dictionary<FzfBindingTrigger, IReadOnlyList<FzfBoundAction>> bound;
    private readonly FrozenDictionary<FzfBindingTrigger, IReadOnlyList<FzfBoundAction>> original;
    private readonly FrozenSet<FzfBindingTrigger> expected;

    private FzfKeymap(Dictionary<FzfBindingTrigger, IReadOnlyList<FzfBoundAction>> bound, IReadOnlyList<FzfBindingTrigger> expect)
    {
        this.bound = bound;
        original = bound.ToFrozenDictionary();
        Expect = expect;
        expected = expect.ToFrozenSet();
    }

    /// <summary>
    /// The keymap fzf starts with. Each <c>--bind</c> trigger replaces its default, a leading <c>+</c> having
    /// appended only to earlier <c>--bind</c> bindings of the trigger. Actions that change the preview window
    /// (<c>toggle-preview</c>, <c>show-preview</c>, <c>hide-preview</c>, <c>change-preview-window</c>) move to the
    /// front of a bound list, keeping their order. An unbound <c>double-click</c> runs what <c>enter</c> runs.
    /// </summary>
    /// <param name="bindings">The <c>--bind</c> and <c>--expect</c> entries.</param>
    /// <param name="settings">The platform, <c>--history</c> and the renderer.</param>
    /// <returns>The keymap.</returns>
    public static FzfKeymap Build(FzfBindings bindings, FzfKeymapSettings settings)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(settings);
        Dictionary<FzfBindingTrigger, IReadOnlyList<FzfBoundAction>> user = bindings.Bindings.ToDictionary(binding => binding.Trigger, binding => binding.Actions);
        if (settings.HasHistory)
        {
            user.TryAdd(FzfBindingTrigger.Key("ctrl-p"), [FzfDefaultKeymap.Plain("prev-history")]);
            user.TryAdd(FzfBindingTrigger.Key("ctrl-n"), [FzfDefaultKeymap.Plain("next-history")]);
        }

        Dictionary<FzfBindingTrigger, IReadOnlyList<FzfBoundAction>> keymap = FzfDefaultKeymap.For(settings.IsWindows);
        foreach ((FzfBindingTrigger trigger, IReadOnlyList<FzfBoundAction> actions) in user)
        {
            keymap[trigger] = PreviewWindowActionsFirst(actions);
        }

        keymap.TryAdd(FzfBindingTrigger.Key("double-click"), keymap.GetValueOrDefault(FzfBindingTrigger.Key("enter"), []));
        FzfKeymap built = new(keymap, bindings.Expect);
        if (settings.EmitsResizeEvents)
        {
            keymap[FzfTriggerEvents.Resize] = [FzfDefaultKeymap.Plain("clear-screen"), .. built.ActionsFor(FzfTriggerEvents.Resize)];
        }

        return built;
    }

    /// <summary>The <c>--expect</c> keys, in the order given: pressing one accepts and prints the key.</summary>
    public IReadOnlyList<FzfBindingTrigger> Expect { get; }

    /// <summary>Every trigger bound now, an empty action list included.</summary>
    public IReadOnlyCollection<FzfBindingTrigger> Triggers => bound.Keys;

    /// <summary>The intervals of the <c>every(N)</c> timers bound now.</summary>
    public IEnumerable<TimeSpan> TimerIntervals => bound.Keys.Where(trigger => trigger.Kind == FzfBindingTriggerKind.Every).Select(trigger => trigger.Interval);

    /// <summary>Whether <paramref name="trigger"/> is an <c>--expect</c> key, which wins over any binding.</summary>
    /// <param name="trigger">The key.</param>
    /// <returns>True for an expected key.</returns>
    public bool IsExpected(FzfBindingTrigger trigger) => expected.Contains(trigger);

    /// <summary>Whether <paramref name="trigger"/> is bound now, even to an empty action list.</summary>
    /// <param name="trigger">The key, event or timer.</param>
    /// <returns>True when bound.</returns>
    public bool IsBound(FzfBindingTrigger trigger) => bound.ContainsKey(trigger);

    /// <summary>The actions bound to <paramref name="trigger"/> now, in order; empty when it is unbound.</summary>
    /// <param name="trigger">The key, event or timer.</param>
    /// <returns>The actions.</returns>
    public IReadOnlyList<FzfBoundAction> ActionsFor(FzfBindingTrigger trigger) => bound.GetValueOrDefault(trigger, []);

    /// <summary>fzf's <c>unbind(KEYS)</c>: each trigger stops running anything.</summary>
    /// <param name="triggers">The triggers.</param>
    public void Unbind(IEnumerable<FzfBindingTrigger> triggers)
    {
        ArgumentNullException.ThrowIfNull(triggers);
        foreach (FzfBindingTrigger trigger in triggers)
        {
            bound.Remove(trigger);
        }
    }

    /// <summary>fzf's <c>rebind(KEYS)</c>: each trigger bound when the finder started runs its starting actions again.</summary>
    /// <param name="triggers">The triggers.</param>
    public void Rebind(IEnumerable<FzfBindingTrigger> triggers)
    {
        ArgumentNullException.ThrowIfNull(triggers);
        foreach (FzfBindingTrigger trigger in triggers)
        {
            Restore(trigger);
        }
    }

    /// <summary>fzf's <c>toggle-bind(KEYS)</c>: each trigger bound now is unbound, and each unbound one is rebound.</summary>
    /// <param name="triggers">The triggers.</param>
    public void ToggleBind(IEnumerable<FzfBindingTrigger> triggers)
    {
        ArgumentNullException.ThrowIfNull(triggers);
        foreach (FzfBindingTrigger trigger in triggers)
        {
            if (!bound.Remove(trigger))
            {
                Restore(trigger);
            }
        }
    }

    private void Restore(FzfBindingTrigger trigger)
    {
        if (original.TryGetValue(trigger, out IReadOnlyList<FzfBoundAction>? actions))
        {
            bound[trigger] = actions;
        }
    }

    private static IReadOnlyList<FzfBoundAction> PreviewWindowActionsFirst(IReadOnlyList<FzfBoundAction> actions) =>
    [
        .. actions.Where(action => PreviewWindowActions.Contains(action.Name)),
        .. actions.Where(action => !PreviewWindowActions.Contains(action.Name)),
    ];
}
