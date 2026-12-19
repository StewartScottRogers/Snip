using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>deselect-all</c>: unmarks the matches; marks on items the query hides stay.</summary>
public sealed class DeselectAllAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "deselect-all";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<FzfSelection>().DeselectAll();
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
