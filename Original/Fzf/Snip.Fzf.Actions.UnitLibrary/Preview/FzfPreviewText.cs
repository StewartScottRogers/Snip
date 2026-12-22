using Snip.Fzf.Options.Typed.PreviewWindow;

namespace Snip.Fzf.Actions.Preview;

/// <summary>
/// Which part of the preview's text is on the screen (fzf's <c>previewer</c>): the finder sets it as text arrives and is
/// drawn, and the scroll actions move <see cref="Offset"/>.
/// </summary>
public sealed class FzfPreviewText
{
    /// <summary>Gets or sets how many lines of text have arrived.</summary>
    public int LineCount { get; set; }

    /// <summary>Gets or sets the line shown first below the header lines, from 0.</summary>
    public int Offset { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the scroll actions work. The finder sets it each time it draws the
    /// text: true when <see cref="Offset"/> is past the header lines, the lines are more than the window's height, or
    /// wrapping filled the window; false when it draws <c>Loading ..</c>.
    /// </summary>
    public bool IsScrollable { get; set; } = true;

    /// <summary>Gets whether the text keeps to its end.</summary>
    public FzfPreviewFollowing Following { get; private set; }

    /// <summary>Starts or ends following whatever the scroll position (fzf's <c>resumableState.Force</c>), as for each new preview command.</summary>
    /// <param name="follow">Whether the layout has <c>follow</c>.</param>
    public void ResetFollowing(bool follow) => Following = follow ? FzfPreviewFollowing.On : FzfPreviewFollowing.Off;

    /// <summary>
    /// fzf's <c>scrollPreviewTo</c>: moves <see cref="Offset"/> towards <paramref name="target"/>, no higher than the
    /// header lines and no lower than the last line; with <c>cycle</c>, past one end comes back at the other. Following
    /// pauses away from the end and resumes at it.
    /// </summary>
    /// <param name="target">The offset wanted.</param>
    /// <param name="layout">The layout in effect.</param>
    /// <param name="height">The window's text lines.</param>
    /// <returns>Whether the offset changed.</returns>
    internal bool ScrollTo(long target, FzfPreviewWindowSpec layout, int height)
    {
        if (!IsScrollable)
        {
            return false;
        }

        int headerLines = (int)Math.Min(layout.HeaderLines, int.MaxValue);
        int bodyLines = LineCount - headerLines;

        // With no line below the header lines fzf 0.76.0 panics here (integer divide by zero, measured); this stays put.
        if (layout.Cycle && bodyLines > 0)
        {
            target = ((target - headerLines + bodyLines) % bodyLines) + headerLines;
        }

        int offset = (int)Math.Max(Math.Min(target, LineCount - 1), headerLines);
        if (offset == Offset)
        {
            return false;
        }

        DragTo(offset, offset >= LineCount - (height - headerLines));
        return true;
    }

    /// <summary>Moves <see cref="Offset"/> to a line known to be inside the text, and pauses or resumes following (fzf's <c>resumableState.Set</c>).</summary>
    /// <param name="offset">The new offset.</param>
    /// <param name="isAtEnd">Whether the last line is then shown.</param>
    internal void DragTo(int offset, bool isAtEnd)
    {
        Offset = offset;
        if (Following != FzfPreviewFollowing.Off)
        {
            Following = isAtEnd ? FzfPreviewFollowing.On : FzfPreviewFollowing.Paused;
        }
    }
}
