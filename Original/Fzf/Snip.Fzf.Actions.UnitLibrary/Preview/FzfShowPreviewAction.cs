using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Preview;

/// <summary><c>show-preview</c>: shows the preview window.</summary>
internal sealed class FzfShowPreviewAction() : FzfPreviewAction("show-preview")
{
    /// <inheritdoc/>
    protected override void Change(FzfPreviewWindow preview, FzfBoundAction action) => preview.Show();
}
