using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// fzf's <c>print-query</c>: ends the finder printing the query, exit code 0, and skips the rest of the list
/// (measured: query <c>an</c>, <c>print-query+change-query(zz)</c> prints <c>an</c> once, even with
/// <c>--print-query</c>).
/// </summary>
internal sealed class FzfPrintQueryAction() : FzfQueryEditingAction("print-query")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.RequestPrintQuery();
        return FzfActionResult.Stop;
    }
}
