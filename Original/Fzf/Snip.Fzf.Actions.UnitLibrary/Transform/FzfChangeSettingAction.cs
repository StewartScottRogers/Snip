using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Transform;

/// <summary>fzf's <c>change-NAME(...)</c>: sets a setting from the action's own text.</summary>
/// <param name="target">The setting.</param>
internal sealed class FzfChangeSettingAction(FzfSettingTarget target) : IFzfAction
{
    /// <inheritdoc/>
    public string Name { get; } = $"change-{target.Name}";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        if (target.CanChange(context))
        {
            target.Change(context, action);
        }

        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
