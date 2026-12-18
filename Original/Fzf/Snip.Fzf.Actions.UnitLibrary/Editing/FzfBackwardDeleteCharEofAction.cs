using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// fzf's <c>backward-delete-char/eof</c>: <c>backward-delete-char</c>, except that on an empty query it quits with exit
/// code 130 instead of raising <c>backward-eof</c>, and the rest of the list is skipped (measured: bound to Backspace,
/// it exits 130 on an empty query and does nothing with the cursor at the start of <c>ab</c>).
/// </summary>
internal sealed class FzfBackwardDeleteCharEofAction() : FzfQueryEditingAction("backward-delete-char/eof")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action) =>
        query.Editor.BackwardDeleteCharEof() ? FzfQuit.Now(query) : FzfActionResult.Continue;
}
