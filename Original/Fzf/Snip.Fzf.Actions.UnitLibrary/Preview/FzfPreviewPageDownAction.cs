namespace Snip.Fzf.Actions.Preview;

/// <summary><c>preview-page-down</c>: scrolls the preview down by the window's height.</summary>
internal sealed class FzfPreviewPageDownAction() : FzfPreviewScrollAction("preview-page-down")
{
    /// <inheritdoc/>
    protected override long Target(FzfPreviewText text, int height) => (long)text.Offset + height;
}
