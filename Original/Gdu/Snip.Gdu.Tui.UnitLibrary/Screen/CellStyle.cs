namespace Snip.Gdu.Tui.Screen;

/// <summary>How a cell is drawn.</summary>
/// <param name="Foreground">The text's colour.</param>
/// <param name="Background">The colour behind it.</param>
/// <param name="IsBold">Whether the text is bold.</param>
internal readonly record struct CellStyle(TerminalColour Foreground, TerminalColour Background = default, bool IsBold = false);
