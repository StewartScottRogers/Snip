using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>down</c>: the cursor one entry down the screen (towards the previous entry in the default layout), wrapping at the end under <c>--cycle</c>.</summary>
public sealed class FzfDownAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "down";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfListMovement.From(context).Move(-1, allowCycle: true);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
