using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>abort</c>: ends the finder printing nothing, exit code 130.</summary>
public sealed class AbortAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "abort";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<IFzfExitRequests>().RequestExit(FzfExitRequest.Abort);
        return ValueTask.FromResult(FzfActionResult.Stop);
    }
}
