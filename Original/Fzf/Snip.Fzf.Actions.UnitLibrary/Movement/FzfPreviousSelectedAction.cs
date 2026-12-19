using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>prev-selected</c> and its alias <c>up-selected</c>: the cursor to the nearest marked entry up the screen, wrapping around the list.</summary>
/// <param name="name">The name it is bound as: <c>prev-selected</c> or <c>up-selected</c>.</param>
public sealed class FzfPreviousSelectedAction(string name) : IFzfAction
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfListMovement.From(context).MoveToMarked(next: false);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
