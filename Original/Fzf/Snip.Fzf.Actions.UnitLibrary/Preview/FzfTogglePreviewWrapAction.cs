using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Preview;

/// <summary><c>toggle-preview-wrap</c>: wraps the preview's long lines, or stops.</summary>
internal sealed class FzfTogglePreviewWrapAction() : FzfPreviewAction("toggle-preview-wrap")
{
    /// <inheritdoc/>
    protected override void Change(FzfPreviewWindow preview, FzfBoundAction action) => preview.ToggleWrap();
}
