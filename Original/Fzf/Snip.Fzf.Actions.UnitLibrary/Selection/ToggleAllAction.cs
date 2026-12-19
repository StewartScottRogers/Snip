using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>toggle-all</c>: unmarks the marked matches and marks the others in list order until the <c>-m</c> limit.</summary>
public sealed class ToggleAllAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "toggle-all";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<FzfSelection>().ToggleAll();
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
