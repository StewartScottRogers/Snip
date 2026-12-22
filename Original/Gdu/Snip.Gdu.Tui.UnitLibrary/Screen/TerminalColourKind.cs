namespace Snip.Gdu.Tui.Screen;

/// <summary>How a <see cref="TerminalColour"/> names its colour.</summary>
internal enum TerminalColourKind
{
    /// <summary>The terminal's own colour.</summary>
    Default,

    /// <summary>An entry of the 256-colour palette.</summary>
    Palette,

    /// <summary>A red, green and blue value.</summary>
    Rgb,
}
