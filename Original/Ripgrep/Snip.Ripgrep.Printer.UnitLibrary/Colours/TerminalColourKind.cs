namespace Snip.Ripgrep.Printer.Colours;

/// <summary>How a <see cref="TerminalColour"/> is given.</summary>
public enum TerminalColourKind
{
    /// <summary>One of the eight named colours.</summary>
    Named,

    /// <summary>A colour number from the 256-colour palette.</summary>
    Ansi256,

    /// <summary>A 24-bit red, green and blue triple.</summary>
    Rgb,
}
