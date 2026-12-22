using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Preview;

/// <summary><c>hide-preview</c>: hides the preview window.</summary>
internal sealed class FzfHidePreviewAction() : FzfPreviewAction("hide-preview")
{
    /// <inheritdoc/>
    protected override void Change(FzfPreviewWindow preview, FzfBoundAction action) => preview.Hide();
}
