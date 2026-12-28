namespace Snip.Fzf.Terminal.Inline;

/// <summary>How fzf's non-fullscreen mode (<c>--height</c>) starts and ends.</summary>
/// <param name="Lines">The lines the finder takes, already resolved from <c>--height</c> (lines, percent, <c>~</c>
/// adaptive or negative) and <c>--min-height</c> against the terminal's size, as fzf's <c>maxHeightFunc</c> gives
/// them; at least 1.</param>
/// <param name="ClearOnExit">Whether the lines are erased on exit (fzf's default) or left as drawn (<c>--no-clear</c>).</param>
/// <param name="Mouse">Whether mouse reporting is wanted (fzf's default; <c>--no-mouse</c> turns it off). Inline mode
/// turns it off anyway when the terminal does not answer the cursor position request.</param>
/// <param name="TerminalProgram">The <c>TERM_PROGRAM</c> variable, which decides what <see cref="FzfStartupQuery"/>
/// asks; null when it is not set.</param>
public sealed record FzfInlineOptions(int Lines, bool ClearOnExit = true, bool Mouse = true, string? TerminalProgram = null);
