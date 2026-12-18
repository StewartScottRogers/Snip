using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// fzf's <c>delete-char/eof</c> (ctrl-d): <c>delete-char</c>, except that on an empty query it quits with exit code 130
/// and the rest of the list is skipped (measured: ctrl-d on an empty query exits 130; at the end of <c>ab</c> it does
/// nothing; at the start of <c>ab</c> it leaves <c>b</c>).
/// </summary>
internal sealed class FzfDeleteCharEofAction() : FzfQueryEditingAction("delete-char/eof")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action) =>
        query.Editor.DeleteCharEof() ? FzfQuit.Now(query) : FzfActionResult.Continue;
}
