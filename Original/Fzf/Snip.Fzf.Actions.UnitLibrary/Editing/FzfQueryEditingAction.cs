using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>An action of the query-editing group: it edits the <see cref="IFzfQueryService"/>'s query at once.</summary>
/// <param name="name">The action's <c>--bind</c> name.</param>
internal abstract class FzfQueryEditingAction(string name) : IFzfAction
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(action);
        return ValueTask.FromResult(Edit(context, context.Get<IFzfQueryService>(), action));
    }

    /// <summary>Does the edit.</summary>
    /// <param name="context">The finder's services.</param>
    /// <param name="query">The query service.</param>
    /// <param name="action">The action as bound.</param>
    /// <returns>Whether the rest of the action list runs.</returns>
    protected abstract FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action);

    /// <summary>
    /// Asks for <c>backward-eof</c> when a backward deletion found the query empty, as fzf sets <c>beof</c>
    /// (measured: Backspace, ctrl-u, ctrl-w and alt-Backspace on an empty query each fire it once; on a query with the
    /// cursor at its start they fire nothing).
    /// </summary>
    /// <param name="context">The finder's services.</param>
    /// <param name="queryWasEmpty">What the editor returned: whether the query was empty.</param>
    /// <returns><see cref="FzfActionResult.Continue"/>.</returns>
    protected static FzfActionResult BackwardEofWhen(FzfActionContext context, bool queryWasEmpty)
    {
        if (queryWasEmpty)
        {
            context.Get<FzfActionDispatcher>().RequestBackwardEof();
        }

        return FzfActionResult.Continue;
    }
}
