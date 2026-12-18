using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// fzf's <c>replace-query</c>: replaces the query with the current item's text, the cursor at its end; with no item
/// it does nothing (measured: query <c>an</c> becomes <c>banana</c>, Left then <c>X</c> gives <c>bananXa</c>; query
/// <c>zz</c> with no match stays <c>zz</c>).
/// </summary>
internal sealed class FzfReplaceQueryAction() : FzfQueryEditingAction("replace-query")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        if (query.CurrentItemText is string text)
        {
            query.Editor.ChangeQuery(text);
        }

        return FzfActionResult.Continue;
    }
}
