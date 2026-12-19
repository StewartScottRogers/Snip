using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>enable-search</c>: lets typing filter again and searches with the query typed meanwhile.</summary>
public sealed class EnableSearchAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "enable-search";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        IFzfSearchSwitches search = context.Get<IFzfSearchSwitches>();
        search.IsSearchPaused = false;
        search.SearchAgain();
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
