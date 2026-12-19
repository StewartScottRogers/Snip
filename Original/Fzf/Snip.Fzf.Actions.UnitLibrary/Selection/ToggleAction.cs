using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>toggle</c>: marks or unmarks the item under the cursor with <c>--multi</c>; a mark past the <c>-m</c> limit does nothing.</summary>
public sealed class ToggleAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "toggle";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<FzfSelection>().ToggleCurrent();
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
