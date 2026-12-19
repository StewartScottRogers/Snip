using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>backward-kill-subword</c>: kills back to where <c>backward-subword</c> would move; on an empty query it raises <c>backward-eof</c>.</summary>
internal sealed class FzfBackwardKillSubwordAction() : FzfQueryEditingAction("backward-kill-subword")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        return BackwardEofWhen(context, query.Editor.BackwardKillSubword());
    }
}
