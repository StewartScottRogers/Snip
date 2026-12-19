using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>clear-query</c>: empties the query, leaving the kill buffer as it was (measured: ctrl-w, then <c>clear-query</c>, then ctrl-y gives back the killed word).</summary>
internal sealed class FzfClearQueryAction() : FzfQueryEditingAction("clear-query")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.ClearQuery();
        return FzfActionResult.Continue;
    }
}
