using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>hide-input</c>: hides the input section; while it is hidden typing leaves the query alone (measured).</summary>
public sealed class HideInputAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "hide-input";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<IFzfInputSwitch>().IsInputHidden = true;
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
