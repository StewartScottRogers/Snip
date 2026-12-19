using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>offset-down</c>: the list one line down the screen with the cursor kept on its entry, or the cursor one entry down when it would leave the screen.</summary>
public sealed class FzfOffsetDownAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "offset-down";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfOffsetMove.Scroll(FzfListMovement.From(context), -1);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
