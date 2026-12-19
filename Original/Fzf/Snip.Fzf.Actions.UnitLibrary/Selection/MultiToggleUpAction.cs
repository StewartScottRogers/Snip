using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary>
/// <c>shift-tab</c>'s default (fzf's <c>actToggleUp</c>, which <c>--bind</c> cannot name): as
/// <see cref="MultiToggleDownAction"/>, running <c>up</c>.
/// </summary>
public sealed class MultiToggleUpAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => FzfInternalActionNames.MultiToggleUp;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken) =>
        SelectionMoves.ToggleThenMoveAsync(context, "up", cancellationToken);
}
