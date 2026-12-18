using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>forward-char</c> (ctrl-f, Right): moves the cursor one rune right, staying put at the end.</summary>
internal sealed class FzfForwardCharAction() : FzfQueryEditingAction("forward-char")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.ForwardChar();
        return FzfActionResult.Continue;
    }
}
