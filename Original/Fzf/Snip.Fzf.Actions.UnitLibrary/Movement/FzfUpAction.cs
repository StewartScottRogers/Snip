using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>up</c>: the cursor one entry up the screen (towards the next entry in the default layout), wrapping at the end under <c>--cycle</c>.</summary>
public sealed class FzfUpAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "up";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfListMovement.From(context).Move(1, allowCycle: true);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
