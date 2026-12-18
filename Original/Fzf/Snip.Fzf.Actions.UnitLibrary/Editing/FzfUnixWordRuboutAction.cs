using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// fzf's <c>unix-word-rubout</c> (ctrl-w), also spelled <c>word-rubout</c>: kills back to the start of the run of
/// non-white-space before the cursor, into the kill buffer; on an empty query it raises <c>backward-eof</c>.
/// </summary>
/// <param name="name">The spelling registered: <c>unix-word-rubout</c> or <c>word-rubout</c>.</param>
internal sealed class FzfUnixWordRuboutAction(string name) : FzfQueryEditingAction(name)
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action) =>
        BackwardEofWhen(context, query.Editor.UnixWordRubout());
}
