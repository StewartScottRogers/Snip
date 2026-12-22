using Snip.Fzf.Actions.Binding;
using Snip.Fzf.Actions.Registry;

[assembly: FzfActionGroup<FzfBindingActionGroup>]

namespace Snip.Fzf.Actions.Binding;

/// <summary>fzf 0.76.0's actions that change the keymap (<c>src/terminal.go</c>, MIT): <c>unbind</c>, <c>rebind</c> and <c>toggle-bind</c>.</summary>
public sealed class FzfBindingActionGroup : IFzfActionGroup
{
    /// <inheritdoc/>
    public void Register(FzfActionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.Add(new FzfUnbindAction());
        registry.Add(new FzfRebindAction());
        registry.Add(new FzfToggleBindAction());
    }
}
