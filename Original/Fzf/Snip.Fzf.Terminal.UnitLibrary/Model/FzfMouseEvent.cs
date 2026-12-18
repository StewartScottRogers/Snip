namespace Snip.Fzf.Terminal.Model;

/// <summary>A mouse action at a cell, counted from zero at the top left of the terminal.</summary>
/// <param name="Row">The row, from zero.</param>
/// <param name="Column">The column, from zero.</param>
/// <param name="Button">The button pressed or released, or the wheel direction.</param>
/// <param name="IsPressed">True for a press, false for a release.</param>
/// <param name="IsDoubleClick">True when this press is the second of a double click (<c>double-click</c>).</param>
/// <param name="Modifiers">The modifiers held (<c>shift-left-click</c>, <c>shift-scroll-up</c>).</param>
public sealed record FzfMouseEvent(int Row, int Column, FzfMouseButton Button, bool IsPressed, bool IsDoubleClick, FzfKeyModifiers Modifiers) : FzfTerminalEvent;
