using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>jump</c>: shows a label on each visible entry; typing one moves the cursor there (<see cref="FzfJumpState"/>).</summary>
public sealed class FzfJumpAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "jump";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<FzfJumpState>().Mode = FzfJumpMode.Enabled;
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
