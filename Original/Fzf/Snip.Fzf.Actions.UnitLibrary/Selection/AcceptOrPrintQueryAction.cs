using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Editing;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>accept-or-print-query</c>: accepts when something is marked or matched, otherwise ends printing the query alone (exit code 0).</summary>
public sealed class AcceptOrPrintQueryAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "accept-or-print-query";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        FzfSelection selection = context.Get<FzfSelection>();
        string query = context.Get<FzfQueryEditor>().Text;
        FzfExitRequest request = selection.MarkedCount > 0 || selection.MatchedCount > 0
            ? FzfExitRequest.Accept(selection, query)
            : FzfExitRequest.PrintQuery(query);
        context.Get<IFzfExitRequests>().RequestExit(request);
        return ValueTask.FromResult(FzfActionResult.Stop);
    }
}
