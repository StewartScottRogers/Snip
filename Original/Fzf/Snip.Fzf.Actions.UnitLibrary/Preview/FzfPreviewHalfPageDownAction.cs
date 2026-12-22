namespace Snip.Fzf.Actions.Preview;

/// <summary><c>preview-half-page-down</c>: scrolls the preview down by half the window's height, rounded down.</summary>
internal sealed class FzfPreviewHalfPageDownAction() : FzfPreviewScrollAction("preview-half-page-down")
{
    /// <inheritdoc/>
    protected override long Target(FzfPreviewText text, int height) => (long)text.Offset + (height / 2);
}
