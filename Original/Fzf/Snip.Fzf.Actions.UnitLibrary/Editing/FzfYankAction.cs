using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>yank</c> (ctrl-y): inserts the kill buffer at the cursor and moves past it.</summary>
internal sealed class FzfYankAction() : FzfQueryEditingAction("yank")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.Yank();
        return FzfActionResult.Continue;
    }
}
