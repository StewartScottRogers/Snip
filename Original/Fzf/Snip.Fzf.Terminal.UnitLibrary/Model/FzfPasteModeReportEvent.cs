namespace Snip.Fzf.Terminal.Model;

/// <summary>
/// The terminal's answer to the bracketed paste mode query (<c>ESC[?2004$p</c> answered by <c>ESC[?2004;Ps$y</c>), which fzf
/// asks at startup so that it can leave the mode as it found it.
/// </summary>
/// <param name="Setting">The report's <c>Ps</c>: 0 when the terminal does not know the mode, 1 set, 2 reset, 3 permanently set, 4 permanently reset.</param>
public sealed record FzfPasteModeReportEvent(int Setting) : FzfTerminalEvent
{
    /// <summary>Whether the terminal said that bracketed paste mode was on.</summary>
    public bool IsOn => Setting is 1 or 3;
}
