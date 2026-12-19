using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>next-selected</c> and its alias <c>down-selected</c>: the cursor to the nearest marked entry down the screen, wrapping around the list.</summary>
/// <param name="name">The name it is bound as: <c>next-selected</c> or <c>down-selected</c>.</param>
public sealed class FzfNextSelectedAction(string name) : IFzfAction
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfListMovement.From(context).MoveToMarked(next: true);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
