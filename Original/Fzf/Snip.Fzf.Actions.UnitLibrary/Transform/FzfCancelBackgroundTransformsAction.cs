using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Transform;

/// <summary>fzf's <c>bg-cancel</c>: kills the running background transforms and ignores those not yet applied.</summary>
internal sealed class FzfCancelBackgroundTransformsAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "bg-cancel";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        context.Get<FzfBackgroundTransforms>().Cancel();
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
