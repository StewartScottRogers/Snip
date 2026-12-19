using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>select-all</c>: marks the matches in list order until the <c>-m</c> limit; marks on items the query hides stay.</summary>
public sealed class SelectAllAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "select-all";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<FzfSelection>().SelectAll();
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
