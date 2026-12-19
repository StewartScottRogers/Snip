using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>untrack-current</c>: stops following the <c>track-current</c> item; <c>--track</c> stays on.</summary>
public sealed class UntrackCurrentAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "untrack-current";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<FzfSelection>().UntrackCurrent();
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
