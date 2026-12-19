using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>jump-accept</c>: shows a label on each visible entry; typing one moves the cursor there and accepts (<see cref="FzfJumpState"/>).</summary>
public sealed class FzfJumpAcceptAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "jump-accept";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<FzfJumpState>().Mode = FzfJumpMode.AcceptEnabled;
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
