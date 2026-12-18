using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>forward-word</c> (alt-f, shift-Right): moves the cursor past the end of the word after it.</summary>
internal sealed class FzfForwardWordAction() : FzfQueryEditingAction("forward-word")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.ForwardWord();
        return FzfActionResult.Continue;
    }
}
