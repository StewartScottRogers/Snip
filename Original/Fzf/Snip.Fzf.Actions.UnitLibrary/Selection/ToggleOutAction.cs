using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>toggle-out</c>: <c>shift-tab</c>'s default (toggle, then <c>up</c>) under <c>--layout=default</c>, <c>tab</c>'s (toggle, then <c>down</c>) under <c>reverse</c> and <c>reverse-list</c>.</summary>
public sealed class ToggleOutAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "toggle-out";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        string toggle = SelectionMoves.IsDefaultLayout(context) ? FzfInternalActionNames.MultiToggleUp : FzfInternalActionNames.MultiToggleDown;
        return SelectionMoves.RunAsync(context, cancellationToken, toggle);
    }
}
