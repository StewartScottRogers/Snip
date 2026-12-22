using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Preview;

/// <summary><c>change-preview(CMD)</c>: replaces the <c>--preview</c> command.</summary>
internal sealed class FzfChangePreviewAction() : FzfPreviewAction("change-preview")
{
    /// <inheritdoc/>
    protected override void Change(FzfPreviewWindow preview, FzfBoundAction action) => preview.ChangeCommand(action.Argument!);
}
