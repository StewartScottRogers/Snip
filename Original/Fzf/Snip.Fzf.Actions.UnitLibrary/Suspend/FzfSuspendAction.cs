using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Suspend;

/// <summary><c>ctrl-z</c>'s default off Windows (fzf's <c>actSigStop</c>): suspends the finder and skips the rest of the list.</summary>
internal sealed class FzfSuspendAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => FzfInternalActionNames.SignalStop;

    /// <inheritdoc/>
    public async ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        await context.Get<IFzfSuspension>().SuspendAsync(cancellationToken);
        return FzfActionResult.Stop;
    }
}
