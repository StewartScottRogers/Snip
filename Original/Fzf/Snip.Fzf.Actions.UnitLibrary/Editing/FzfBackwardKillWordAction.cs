using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>backward-kill-word</c> (alt-Backspace): kills back to the start of the word before the cursor; on an empty query it raises <c>backward-eof</c>.</summary>
internal sealed class FzfBackwardKillWordAction() : FzfQueryEditingAction("backward-kill-word")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        return BackwardEofWhen(context, query.Editor.BackwardKillWord());
    }
}
