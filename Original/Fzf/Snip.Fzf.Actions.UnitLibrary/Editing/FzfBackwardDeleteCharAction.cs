using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>backward-delete-char</c> (Backspace, ctrl-Backspace): deletes the rune before the cursor; on an empty query it raises <c>backward-eof</c> instead.</summary>
internal sealed class FzfBackwardDeleteCharAction() : FzfQueryEditingAction("backward-delete-char")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        return BackwardEofWhen(context, query.Editor.BackwardDeleteChar());
    }
}
