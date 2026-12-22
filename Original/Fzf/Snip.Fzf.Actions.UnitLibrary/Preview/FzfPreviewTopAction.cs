namespace Snip.Fzf.Actions.Preview;

/// <summary><c>preview-top</c>: scrolls the preview to its first line (with <c>cycle</c> and header lines, to its end: measured, <c>cycle,~2</c> on 100 lines shows line 99).</summary>
internal sealed class FzfPreviewTopAction() : FzfPreviewScrollAction("preview-top")
{
    /// <inheritdoc/>
    protected override long Target(FzfPreviewText text, int height) => 0;
}
