using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.History;

/// <summary>
/// An action that puts another <c>--history</c> entry in the query, tabs as spaces and the cursor at its end; without
/// <c>--history</c> it does nothing (measured).
/// </summary>
/// <param name="name">The action's <c>--bind</c> name.</param>
internal abstract class FzfHistoryAction(string name) : IFzfAction
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(action);
        IFzfQueryService query = context.Get<IFzfQueryService>();
        if (Step(context.Get<IFzfHistoryService>(), query.Editor.Text) is string entry)
        {
            query.Editor.ChangeQuery(entry.Replace('\t', ' '));
        }

        return ValueTask.FromResult(FzfActionResult.Continue);
    }

    /// <summary>Steps through the history.</summary>
    /// <param name="history">The history.</param>
    /// <param name="query">The query now.</param>
    /// <returns>The entry stepped to, or <see langword="null"/> without <c>--history</c>.</returns>
    protected abstract string? Step(IFzfHistoryService history, string query);
}
