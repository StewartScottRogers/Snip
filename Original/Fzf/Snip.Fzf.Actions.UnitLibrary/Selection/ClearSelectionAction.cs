using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>clear-selection</c> and its older name <c>clear-multi</c>: unmarks every item, matched or not, with <c>--multi</c>.</summary>
/// <param name="name">The name the action is bound by: <c>clear-selection</c> or <c>clear-multi</c>.</param>
public sealed class ClearSelectionAction(string name) : IFzfAction
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Get<FzfSelection>().ClearMarks();
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
