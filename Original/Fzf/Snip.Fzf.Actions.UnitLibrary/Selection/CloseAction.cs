using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>close</c>: hides a shown preview window, or aborts when none is shown.</summary>
public sealed class CloseAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "close";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        IFzfPreviewWindowSwitch preview = context.Get<IFzfPreviewWindowSwitch>();
        if (preview.IsPreviewShown)
        {
            preview.HidePreview();
            return ValueTask.FromResult(FzfActionResult.Continue);
        }

        context.Get<IFzfExitRequests>().RequestExit(FzfExitRequest.Abort);
        return ValueTask.FromResult(FzfActionResult.Stop);
    }
}
