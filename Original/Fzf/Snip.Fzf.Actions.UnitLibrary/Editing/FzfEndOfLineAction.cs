using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>end-of-line</c> (ctrl-e, End): moves the cursor to the end of the query.</summary>
internal sealed class FzfEndOfLineAction() : FzfQueryEditingAction("end-of-line")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.EndOfLine();
        return FzfActionResult.Continue;
    }
}
