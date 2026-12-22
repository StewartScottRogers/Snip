namespace Snip.Fzf.Actions.Preview;

/// <summary><c>preview-up</c>: scrolls the preview up a line.</summary>
internal sealed class FzfPreviewUpAction() : FzfPreviewScrollAction("preview-up")
{
    /// <inheritdoc/>
    protected override long Target(FzfPreviewText text, int height) => (long)text.Offset - 1;
}
