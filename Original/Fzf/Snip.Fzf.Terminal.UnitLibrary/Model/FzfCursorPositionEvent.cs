namespace Snip.Fzf.Terminal.Model;

/// <summary>The terminal's answer to a cursor position request (<c>ESC[6n</c> answered by <c>ESC[row;colR</c>), counted from zero.</summary>
/// <param name="Row">The cursor's row, from zero (the report's row less one).</param>
/// <param name="Column">The cursor's column, from zero (the report's column less one).</param>
public sealed record FzfCursorPositionEvent(int Row, int Column) : FzfTerminalEvent;
