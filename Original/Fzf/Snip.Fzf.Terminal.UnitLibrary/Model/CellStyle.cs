namespace Snip.Fzf.Terminal.Model;

/// <summary>How a cell is drawn: its foreground and background colours and its attributes.</summary>
/// <param name="Foreground">The text colour.</param>
/// <param name="Background">The background colour.</param>
/// <param name="Attributes">Bold, dim, italic, underline, blink, reverse and strikethrough.</param>
public readonly record struct CellStyle(TerminalColour Foreground, TerminalColour Background, CellAttributes Attributes)
{
    /// <summary>Default colours and no attributes; also <c>default(CellStyle)</c>.</summary>
    public static CellStyle Default => default;
}
