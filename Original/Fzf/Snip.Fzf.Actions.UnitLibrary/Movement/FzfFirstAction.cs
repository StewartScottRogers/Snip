using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>first</c> and its alias <c>top</c>: the cursor to the first entry of the results.</summary>
/// <param name="name">The name it is bound as: <c>first</c> or <c>top</c>.</param>
public sealed class FzfFirstAction(string name) : IFzfAction
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfListMovement.From(context).SetAndConstrain(0);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
