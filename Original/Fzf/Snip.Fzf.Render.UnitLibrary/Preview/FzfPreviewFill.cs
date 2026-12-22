namespace Snip.Fzf.Render.Preview;

/// <summary>Where writing text left the cursor of the preview's text, fzf 0.76.0's <c>tui.FillReturn</c>.</summary>
internal enum FzfPreviewFill
{
    /// <summary>The row has room left (<c>FillContinue</c>).</summary>
    RoomLeft,

    /// <summary>The text filled its row, and the cursor is at the start of the next one (<c>FillNextLine</c>).</summary>
    NextRow,

    /// <summary>The text reached the end of the last row (<c>FillSuspend</c>).</summary>
    WindowFull,
}
