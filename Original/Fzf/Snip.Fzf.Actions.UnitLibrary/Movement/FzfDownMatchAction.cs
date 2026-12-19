using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>down-match</c>: as <c>down</c>, but in raw mode on to the next entry the query matches, staying when there is none that way.</summary>
public sealed class FzfDownMatchAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "down-match";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfListMovement.From(context).MoveToMatch(-1);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
