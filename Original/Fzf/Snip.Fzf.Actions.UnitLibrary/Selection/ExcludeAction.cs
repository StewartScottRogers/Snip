using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>exclude</c>: removes the item under the cursor from the candidates for the rest of the session, and its mark.</summary>
public sealed class ExcludeAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "exclude";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        FzfSelection selection = context.Get<FzfSelection>();
        if (selection.Current is { } current)
        {
            selection.Deselect(current.Item);
            context.Get<IFzfItemExclusion>().Exclude([current.Index]);
        }

        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
