using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Preview;

/// <summary><c>toggle-preview</c>: hides the preview window, or shows it.</summary>
internal sealed class FzfTogglePreviewAction() : FzfPreviewAction("toggle-preview")
{
    /// <inheritdoc/>
    protected override void Change(FzfPreviewWindow preview, FzfBoundAction action) => preview.Toggle();
}
