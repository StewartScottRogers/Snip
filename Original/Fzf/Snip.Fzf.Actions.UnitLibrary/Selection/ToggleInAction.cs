using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>toggle-in</c>: <c>tab</c>'s default (toggle, then <c>down</c>) under <c>--layout=default</c>, <c>shift-tab</c>'s (toggle, then <c>up</c>) under <c>reverse</c> and <c>reverse-list</c>.</summary>
public sealed class ToggleInAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "toggle-in";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        string toggle = SelectionMoves.IsDefaultLayout(context) ? FzfInternalActionNames.MultiToggleDown : FzfInternalActionNames.MultiToggleUp;
        return SelectionMoves.RunAsync(context, cancellationToken, toggle);
    }
}
