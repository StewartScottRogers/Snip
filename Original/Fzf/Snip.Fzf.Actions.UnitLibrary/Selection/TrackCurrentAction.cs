using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>track-current</c> and its older name <c>track</c>: follows the item under the cursor, unless <c>--track</c> is on.</summary>
/// <param name="name">The name the action is bound by: <c>track-current</c> or <c>track</c>.</param>
public sealed class TrackCurrentAction(string name) : IFzfAction
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<FzfSelection>().TrackCurrent();
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
