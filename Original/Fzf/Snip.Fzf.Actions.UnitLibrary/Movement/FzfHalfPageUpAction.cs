using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>half-page-up</c>: the cursor half the list lines up the screen.</summary>
public sealed class FzfHalfPageUpAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "half-page-up";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfPageMove.Move(FzfListMovement.From(context), 1, halfPage: true);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
