using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>toggle-down</c>: <c>toggle</c> then <c>down</c>, as fzf 0.76.0 expands the name; the cursor moves whether or not the mark changed.</summary>
public sealed class ToggleDownAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "toggle-down";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        return SelectionMoves.RunAsync(context, cancellationToken, "toggle", "down");
    }
}
