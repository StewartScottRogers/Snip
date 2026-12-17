namespace Snip.Bat.Options;

/// <summary>The value of bat's --terminal-width (or BAT_WIDTH): a width, or an offset to the terminal's.</summary>
/// <param name="Value">The width, or the signed offset when <paramref name="IsOffset"/> is true.</param>
/// <param name="IsOffset">True when the value began with '+' or '-' and adjusts the measured width.</param>
public readonly record struct BatTerminalWidth(int Value, bool IsOffset);
