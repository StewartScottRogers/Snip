using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>last</c>: the cursor to the last entry of the results.</summary>
public sealed class FzfLastAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "last";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfListMovement movement = FzfListMovement.From(context);
        movement.SetAndConstrain(movement.Selection.Results.Count - 1);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
