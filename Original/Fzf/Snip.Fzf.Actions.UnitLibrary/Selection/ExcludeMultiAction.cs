using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary>
/// <c>exclude-multi</c>: removes the marked items from the candidates for the rest of the session and clears the
/// marks, or removes the item under the cursor when nothing is marked.
/// </summary>
public sealed class ExcludeMultiAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "exclude-multi";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        FzfSelection selection = context.Get<FzfSelection>();
        List<int> excluded = selection.MarkedCount > 0
            ? [.. selection.Marks.Select(item => item.Index)]
            : [.. selection.Current is { } current ? [current.Index] : Array.Empty<int>()];
        selection.ClearMarks();
        context.Get<IFzfItemExclusion>().Exclude(excluded);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
