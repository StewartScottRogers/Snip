namespace Snip.Fzf.Actions.Preview;

/// <summary><c>preview-page-up</c>: scrolls the preview up by the window's height.</summary>
internal sealed class FzfPreviewPageUpAction() : FzfPreviewScrollAction("preview-page-up")
{
    /// <inheritdoc/>
    protected override long Target(FzfPreviewText text, int height) => (long)text.Offset - height;
}
