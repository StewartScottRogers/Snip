using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>backward-subword</c>: <c>backward-word</c> that also stops where a lower-case letter meets an upper-case one.</summary>
internal sealed class FzfBackwardSubwordAction() : FzfQueryEditingAction("backward-subword")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.BackwardSubword();
        return FzfActionResult.Continue;
    }
}
