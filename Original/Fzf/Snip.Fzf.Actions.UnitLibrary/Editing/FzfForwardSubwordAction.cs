using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>forward-subword</c>: <c>forward-word</c> that also stops where a lower-case letter meets an upper-case one.</summary>
internal sealed class FzfForwardSubwordAction() : FzfQueryEditingAction("forward-subword")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        query.Editor.ForwardSubword();
        return FzfActionResult.Continue;
    }
}
