using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>show-input</c>: shows the input section again.</summary>
public sealed class ShowInputAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "show-input";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<IFzfInputSwitch>().IsInputHidden = false;
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
