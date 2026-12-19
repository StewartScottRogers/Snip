using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// fzf's <c>change-query(...)</c>: replaces the query with its text and puts the cursor at the end; the same text
/// raises no <c>change</c> (measured: <c>change-query(an)</c> on <c>an</c> logs no change).
/// </summary>
internal sealed class FzfChangeQueryAction() : FzfQueryEditingAction("change-query")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.ChangeQuery(action.Argument ?? string.Empty);
        return FzfActionResult.Continue;
    }
}
