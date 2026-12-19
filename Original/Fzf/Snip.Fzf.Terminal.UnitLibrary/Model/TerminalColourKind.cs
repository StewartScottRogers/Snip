namespace Snip.Fzf.Terminal.Model;

/// <summary>Which kind of colour a <see cref="TerminalColour"/> is.</summary>
public enum TerminalColourKind
{
    /// <summary>The terminal's own default foreground or background.</summary>
    Default,

    /// <summary>An ANSI palette index, 0 to 255.</summary>
    Ansi,

    /// <summary>A 24-bit RGB colour.</summary>
    Rgb,
}
