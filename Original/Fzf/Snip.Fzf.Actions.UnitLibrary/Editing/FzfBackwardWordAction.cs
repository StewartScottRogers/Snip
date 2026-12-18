using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>backward-word</c> (alt-b, shift-Left): moves the cursor to the start of the word before it.</summary>
internal sealed class FzfBackwardWordAction() : FzfQueryEditingAction("backward-word")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.BackwardWord();
        return FzfActionResult.Continue;
    }
}
