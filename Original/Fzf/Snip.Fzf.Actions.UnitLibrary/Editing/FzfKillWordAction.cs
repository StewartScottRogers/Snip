using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>kill-word</c> (alt-d): kills forward to where <c>forward-word</c> would move, into the kill buffer.</summary>
internal sealed class FzfKillWordAction() : FzfQueryEditingAction("kill-word")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.KillWord();
        return FzfActionResult.Continue;
    }
}
