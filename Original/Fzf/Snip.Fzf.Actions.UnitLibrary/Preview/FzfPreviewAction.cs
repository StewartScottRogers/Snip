using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Preview;

/// <summary>An action on the preview window; the rest of the action list always goes on.</summary>
/// <param name="name">The action's <c>--bind</c> name.</param>
internal abstract class FzfPreviewAction(string name) : IFzfAction
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(action);
        Change(context.Get<FzfPreviewWindow>(), action);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }

    /// <summary>Makes the action's change.</summary>
    /// <param name="preview">The preview window.</param>
    /// <param name="action">The action as bound.</param>
    protected abstract void Change(FzfPreviewWindow preview, FzfBoundAction action);
}
