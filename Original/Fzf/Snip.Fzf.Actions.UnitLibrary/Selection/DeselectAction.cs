using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>deselect</c>: unmarks the item under the cursor.</summary>
public sealed class DeselectAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "deselect";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        FzfSelection selection = context.Get<FzfSelection>();
        if (selection.Current is { } current)
        {
            selection.Deselect(current.Item);
        }

        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
