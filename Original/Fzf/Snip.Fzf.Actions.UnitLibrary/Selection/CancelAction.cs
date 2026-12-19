using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Editing;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>cancel</c>: clears a query into the kill buffer, or aborts when the query is already empty.</summary>
public sealed class CancelAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "cancel";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!context.Get<FzfQueryEditor>().Cancel())
        {
            return ValueTask.FromResult(FzfActionResult.Continue);
        }

        context.Get<IFzfExitRequests>().RequestExit(FzfExitRequest.Abort);
        return ValueTask.FromResult(FzfActionResult.Stop);
    }
}
