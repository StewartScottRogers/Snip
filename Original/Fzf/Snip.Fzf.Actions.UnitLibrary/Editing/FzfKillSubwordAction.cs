using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>kill-subword</c>: kills forward to where <c>forward-subword</c> would move, into the kill buffer.</summary>
internal sealed class FzfKillSubwordAction() : FzfQueryEditingAction("kill-subword")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.KillSubword();
        return FzfActionResult.Continue;
    }
}
