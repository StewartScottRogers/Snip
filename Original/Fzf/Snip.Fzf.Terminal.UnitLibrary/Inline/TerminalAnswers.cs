using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Inline;

/// <summary>What the terminal answered while <see cref="CursorReportWait"/> waited.</summary>
/// <param name="CursorPositions">The cursor position reports, in order; fewer than wanted when the time ran out.</param>
/// <param name="PasteMode">The first bracketed paste mode report; null when none came.</param>
internal sealed record TerminalAnswers(IReadOnlyList<FzfCursorPositionEvent> CursorPositions, FzfPasteModeReportEvent? PasteMode);
