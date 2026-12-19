using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>disable-search</c>: leaves the results as they are while the query changes (<c>--disabled</c>).</summary>
public sealed class DisableSearchAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "disable-search";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<IFzfSearchSwitches>().IsSearchPaused = true;
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
