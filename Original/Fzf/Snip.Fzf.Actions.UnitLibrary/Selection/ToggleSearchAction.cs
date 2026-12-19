using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>toggle-search</c>: <c>disable-search</c> when searching, <c>enable-search</c> when paused.</summary>
public sealed class ToggleSearchAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "toggle-search";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        IFzfSearchSwitches search = context.Get<IFzfSearchSwitches>();
        search.IsSearchPaused = !search.IsSearchPaused;
        if (!search.IsSearchPaused)
        {
            search.SearchAgain();
        }
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
