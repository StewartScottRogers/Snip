using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Preview;

/// <summary><c>refresh-preview</c>: runs the preview command again.</summary>
internal sealed class FzfRefreshPreviewAction() : FzfPreviewAction("refresh-preview")
{
    /// <inheritdoc/>
    protected override void Change(FzfPreviewWindow preview, FzfBoundAction action) => preview.Refresh();
}
