using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>toggle-sort</c>: turns ranking on or off and searches again (measured: <c>b</c> over <c>ab b xb</c> lists <c>b</c> first, then <c>ab</c> once toggled).</summary>
public sealed class ToggleSortAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "toggle-sort";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        IFzfSearchSwitches search = context.Get<IFzfSearchSwitches>();
        search.IsSorted = !search.IsSorted;
        search.SearchAgain();
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
