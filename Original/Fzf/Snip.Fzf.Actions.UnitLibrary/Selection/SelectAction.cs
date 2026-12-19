using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>select</c>: marks the item under the cursor with <c>--multi</c>, unless the <c>-m</c> limit is reached.</summary>
public sealed class SelectAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "select";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        FzfSelection selection = context.Get<FzfSelection>();
        if (selection.Current is { } current)
        {
            selection.Select(current.Item);
        }

        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
