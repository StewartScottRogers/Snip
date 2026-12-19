using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>toggle-input</c>: hides the input section, or shows it.</summary>
public sealed class ToggleInputAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "toggle-input";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        IFzfInputSwitch input = context.Get<IFzfInputSwitch>();
        input.IsInputHidden = !input.IsInputHidden;
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
