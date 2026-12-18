namespace Snip.Fzf.Process.Running;

/// <summary>Where the preview window is and how big, as fzf exports it to child processes.</summary>
/// <param name="Lines">The preview window's height in lines (<c>FZF_PREVIEW_LINES</c>, and <c>LINES</c> for a preview command).</param>
/// <param name="Columns">Its width in columns (<c>FZF_PREVIEW_COLUMNS</c>, and <c>COLUMNS</c> for a preview command).</param>
/// <param name="Top">Its top row on the screen, counted from 0 (<c>FZF_PREVIEW_TOP</c>).</param>
/// <param name="Left">Its left column, counted from 0 (<c>FZF_PREVIEW_LEFT</c>).</param>
public sealed record FzfPreviewArea(int Lines, int Columns, int Top, int Left);
