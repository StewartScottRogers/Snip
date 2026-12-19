using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary>
/// <c>tab</c>'s default (fzf's <c>actToggleDown</c>, which <c>--bind</c> cannot name): with <c>--multi</c>, toggles the
/// item under the cursor and, when the mark changed, runs <c>down</c>. Without <c>--multi</c>, at the <c>-m</c> limit or
/// with nothing matched it does nothing and the cursor stays.
/// </summary>
public sealed class MultiToggleDownAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => FzfInternalActionNames.MultiToggleDown;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken) =>
        SelectionMoves.ToggleThenMoveAsync(context, "down", cancellationToken);
}
