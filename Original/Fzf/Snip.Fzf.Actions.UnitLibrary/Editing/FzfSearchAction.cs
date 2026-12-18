using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// fzf's <c>search(...)</c>: searches its text in place of the query, even under <c>--disabled</c>, until the query
/// changes; the query itself stays as it was (see <see cref="FzfSearchInput"/>).
/// </summary>
internal sealed class FzfSearchAction() : FzfQueryEditingAction("search")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.SearchInput.Override(action.Argument ?? string.Empty);
        return FzfActionResult.Continue;
    }
}
