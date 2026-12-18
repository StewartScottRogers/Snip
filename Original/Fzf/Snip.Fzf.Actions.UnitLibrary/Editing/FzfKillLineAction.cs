using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>kill-line</c>: kills from the cursor to the end of the query, into the kill buffer.</summary>
internal sealed class FzfKillLineAction() : FzfQueryEditingAction("kill-line")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.KillLine();
        return FzfActionResult.Continue;
    }
}
