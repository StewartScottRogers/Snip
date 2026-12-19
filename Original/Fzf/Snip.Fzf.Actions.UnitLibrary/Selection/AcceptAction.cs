using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Editing;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>accept</c>: ends the finder with the marked items, or the item under the cursor (exit code 1 with neither).</summary>
public sealed class AcceptAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "accept";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<IFzfExitRequests>().RequestExit(FzfExitRequest.Accept(context.Get<FzfSelection>(), context.Get<FzfQueryEditor>().Text));
        return ValueTask.FromResult(FzfActionResult.Stop);
    }
}
