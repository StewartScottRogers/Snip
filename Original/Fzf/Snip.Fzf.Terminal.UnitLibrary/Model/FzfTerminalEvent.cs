namespace Snip.Fzf.Terminal.Model;

/// <summary>
/// One thing the terminal delivered: a <see cref="FzfKeyEvent"/>, <see cref="FzfMouseEvent"/>,
/// <see cref="FzfResizeEvent"/>, <see cref="FzfCursorPositionEvent"/>, <see cref="FzfPasteModeReportEvent"/> or
/// <see cref="FzfPasteEvent"/>.
/// Every case has value equality, so tests compare events with <c>Assert.AreEqual</c>.
/// </summary>
public abstract record FzfTerminalEvent;
