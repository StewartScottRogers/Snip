namespace Snip.Fzf.Actions.Preview;

/// <summary><c>preview-down</c>: scrolls the preview down a line.</summary>
internal sealed class FzfPreviewDownAction() : FzfPreviewScrollAction("preview-down")
{
    /// <inheritdoc/>
    protected override long Target(FzfPreviewText text, int height) => (long)text.Offset + 1;
}
