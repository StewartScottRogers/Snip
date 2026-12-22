using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Transform;

/// <summary>One setting that <c>change-NAME</c>, <c>transform-NAME</c> and <c>bg-transform-NAME</c> change.</summary>
/// <param name="name">The setting's name in those actions: <c>prompt</c>, <c>with-nth</c>.</param>
internal abstract class FzfSettingTarget(string name) : IFzfTransformTarget
{
    /// <summary>Gets the setting's name in the actions.</summary>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public virtual bool TakesEveryLine => false;

    /// <inheritdoc/>
    public virtual bool CanChange(FzfActionContext context) => true;

    /// <summary>Sets the setting from <paramref name="value"/>, ignoring a value fzf does not accept.</summary>
    /// <param name="context">The finder's services.</param>
    /// <param name="value">The value.</param>
    public abstract void Set(FzfActionContext context, string value);

    /// <summary>Does <c>change-NAME(...)</c>: sets the setting from the action's argument.</summary>
    /// <param name="context">The finder's services.</param>
    /// <param name="action">The action as bound.</param>
    public virtual void Change(FzfActionContext context, FzfBoundAction action) => Set(context, action.Argument ?? string.Empty);

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ApplyAsync(FzfActionContext context, FzfTransformOutput output, CancellationToken cancellationToken)
    {
        Set(context, output.Text);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
