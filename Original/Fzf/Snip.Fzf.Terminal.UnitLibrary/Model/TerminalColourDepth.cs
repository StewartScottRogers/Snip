namespace Snip.Fzf.Terminal.Model;

/// <summary>How many colours a terminal can show; <see cref="None"/> means it shows no colour at all.</summary>
public enum TerminalColourDepth
{
    /// <summary>No colour: fzf's <c>--no-color</c>, or a terminal that has none.</summary>
    None,

    /// <summary>The 16 basic ANSI colours (fzf's <c>--color=16</c>).</summary>
    Basic16,

    /// <summary>The 256-colour palette.</summary>
    Extended256,

    /// <summary>24-bit RGB colour.</summary>
    TrueColour,
}
