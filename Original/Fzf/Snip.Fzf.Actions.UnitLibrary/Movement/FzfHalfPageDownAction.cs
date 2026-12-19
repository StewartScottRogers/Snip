using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>half-page-down</c>: the cursor half the list lines down the screen.</summary>
public sealed class FzfHalfPageDownAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "half-page-down";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfPageMove.Move(FzfListMovement.From(context), -1, halfPage: true);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
