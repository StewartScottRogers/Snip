using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>beginning-of-line</c> (ctrl-a, Home): moves the cursor to the start of the query.</summary>
internal sealed class FzfBeginningOfLineAction() : FzfQueryEditingAction("beginning-of-line")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.BeginningOfLine();
        return FzfActionResult.Continue;
    }
}
