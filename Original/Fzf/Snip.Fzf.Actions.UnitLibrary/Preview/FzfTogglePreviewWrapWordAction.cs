using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Preview;

/// <summary><c>toggle-preview-wrap-word</c>: wraps the preview's long lines at words, or stops wrapping.</summary>
internal sealed class FzfTogglePreviewWrapWordAction() : FzfPreviewAction("toggle-preview-wrap-word")
{
    /// <inheritdoc/>
    protected override void Change(FzfPreviewWindow preview, FzfBoundAction action) => preview.ToggleWrapWord();
}
