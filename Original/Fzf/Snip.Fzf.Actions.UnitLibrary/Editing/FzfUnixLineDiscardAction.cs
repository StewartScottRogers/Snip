using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// fzf's <c>unix-line-discard</c> (ctrl-u), also spelled <c>line-discard</c>: kills from the start of the query to the
/// cursor, into the kill buffer; on an empty query it raises <c>backward-eof</c>.
/// </summary>
/// <param name="name">The spelling registered: <c>unix-line-discard</c> or <c>line-discard</c>.</param>
internal sealed class FzfUnixLineDiscardAction(string name) : FzfQueryEditingAction(name)
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action) =>
        BackwardEofWhen(context, query.Editor.UnixLineDiscard());
}
