using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>toggle-track</c>: turns <c>--track</c> on or off; a <c>track-current</c> item stays tracked.</summary>
public sealed class ToggleTrackAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "toggle-track";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<FzfSelection>().ToggleTrack();
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
