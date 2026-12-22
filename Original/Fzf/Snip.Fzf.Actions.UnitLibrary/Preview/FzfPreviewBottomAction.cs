namespace Snip.Fzf.Actions.Preview;

/// <summary><c>preview-bottom</c>: scrolls the preview so that its last line is at the bottom, no wrapping counted.</summary>
internal sealed class FzfPreviewBottomAction() : FzfPreviewScrollAction("preview-bottom")
{
    /// <inheritdoc/>
    protected override long Target(FzfPreviewText text, int height) => (long)text.LineCount - height;
}
