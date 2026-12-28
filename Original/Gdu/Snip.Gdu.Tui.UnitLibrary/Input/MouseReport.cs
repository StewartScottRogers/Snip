namespace Snip.Gdu.Tui.Input;

/// <summary>One SGR mouse report of the terminal, <c>ESC[&lt;code;column;row</c> and <c>M</c> or <c>m</c>, as it was sent.</summary>
/// <param name="Code">The button code, with its bits for motion, the wheel and the modifiers.</param>
/// <param name="IsRelease">Whether it ended in <c>m</c>.</param>
/// <param name="Column">The column, from 0; it may lie outside the screen.</param>
/// <param name="Row">The row, from 0; it may lie outside the screen.</param>
internal readonly record struct MouseReport(int Code, bool IsRelease, int Column, int Row);
