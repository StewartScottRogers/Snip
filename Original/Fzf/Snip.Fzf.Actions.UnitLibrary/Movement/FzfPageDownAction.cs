using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>page-down</c>: the cursor a page (the list lines less one) down the screen.</summary>
public sealed class FzfPageDownAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "page-down";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfPageMove.Move(FzfListMovement.From(context), -1, halfPage: false);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
