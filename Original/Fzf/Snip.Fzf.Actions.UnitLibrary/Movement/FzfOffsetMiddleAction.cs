using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>offset-middle</c>: the list scrolled so the cursor's entry is in the middle of the screen, as far as the list allows.</summary>
public sealed class FzfOffsetMiddleAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "offset-middle";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfListMovement movement = FzfListMovement.From(context);
        FzfListConstraint.Apply(movement.Selection, movement.Viewport, int.MaxValue);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
