using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>toggle-track-current</c>: follows the item under the cursor, or stops following it; <c>--track</c> stays on.</summary>
public sealed class ToggleTrackCurrentAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "toggle-track-current";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<FzfSelection>().ToggleTrackCurrent();
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
