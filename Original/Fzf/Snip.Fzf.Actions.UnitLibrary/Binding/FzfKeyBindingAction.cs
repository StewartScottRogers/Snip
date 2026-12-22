using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Binding;

/// <summary>
/// An action that changes what the keys and events of its argument run. A key named twice, by whatever spelling, counts
/// once (measured: <c>toggle-bind(x,x)</c> unbinds <c>x</c>).
/// </summary>
/// <param name="name">The action's <c>--bind</c> name.</param>
internal abstract class FzfKeyBindingAction(string name) : IFzfAction
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(action);
        Change(context.Get<FzfKeymap>(), FzfKeyList.Parse(action.Argument!).Distinct());
        return ValueTask.FromResult(FzfActionResult.Continue);
    }

    /// <summary>Changes the bindings.</summary>
    /// <param name="keymap">The keymap the dispatcher reads.</param>
    /// <param name="triggers">The keys and events, each once.</param>
    protected abstract void Change(FzfKeymap keymap, IEnumerable<FzfBindingTrigger> triggers);
}
