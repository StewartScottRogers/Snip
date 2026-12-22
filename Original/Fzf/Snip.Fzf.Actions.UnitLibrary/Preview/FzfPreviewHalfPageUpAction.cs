namespace Snip.Fzf.Actions.Preview;

/// <summary><c>preview-half-page-up</c>: scrolls the preview up by half the window's height, rounded down.</summary>
internal sealed class FzfPreviewHalfPageUpAction() : FzfPreviewScrollAction("preview-half-page-up")
{
    /// <inheritdoc/>
    protected override long Target(FzfPreviewText text, int height) => (long)text.Offset - (height / 2);
}
