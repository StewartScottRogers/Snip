using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Editing;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary>
/// <c>accept-non-empty</c>: accepts only when something is marked or matched, or when every record is read and there
/// were none; otherwise does nothing and the rest of the list runs.
/// </summary>
public sealed class AcceptNonEmptyAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "accept-non-empty";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        FzfSelection selection = context.Get<FzfSelection>();
        if (!HasSomethingToAccept(selection) && !IsEmptyInputReadToTheEnd(context, selection))
        {
            return ValueTask.FromResult(FzfActionResult.Continue);
        }

        context.Get<IFzfExitRequests>().RequestExit(FzfExitRequest.Accept(selection, context.Get<FzfQueryEditor>().Text));
        return ValueTask.FromResult(FzfActionResult.Stop);
    }

    private static bool HasSomethingToAccept(FzfSelection selection) => selection.MarkedCount > 0 || selection.MatchedCount > 0;

    private static bool IsEmptyInputReadToTheEnd(FzfActionContext context, FzfSelection selection) =>
        !context.Get<IFzfSourceProgress>().IsReading && selection.TotalCount == 0;
}
