using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>offset-up</c>: the list one line up the screen with the cursor kept on its entry, or the cursor one entry up when it would leave the screen.</summary>
public sealed class FzfOffsetUpAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "offset-up";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfOffsetMove.Scroll(FzfListMovement.From(context), 1);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
