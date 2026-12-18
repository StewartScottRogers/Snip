using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>delete-char</c> (Delete): deletes the rune at the cursor; at the end of the query it does nothing.</summary>
internal sealed class FzfDeleteCharAction() : FzfQueryEditingAction("delete-char")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.DeleteChar();
        return FzfActionResult.Continue;
    }
}
