using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>backward-char</c> (ctrl-b, Left): moves the cursor one rune left, staying put at the start.</summary>
internal sealed class FzfBackwardCharAction() : FzfQueryEditingAction("backward-char")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.BackwardChar();
        return FzfActionResult.Continue;
    }
}
