namespace Snip.Fzf.Terminal.Model;

/// <summary>A foreground or background colour: the terminal's default, an ANSI index (0-255) or an RGB value.</summary>
public readonly record struct TerminalColour
{
    private TerminalColour(TerminalColourKind kind, int value)
    {
        Kind = kind;
        Value = value;
    }

    /// <summary>The terminal's default colour; also <c>default(TerminalColour)</c>.</summary>
    public static TerminalColour Default => default;

    /// <summary>Which kind of colour this is.</summary>
    public TerminalColourKind Kind { get; }

    /// <summary>The ANSI index for <see cref="TerminalColourKind.Ansi"/>, <c>0xRRGGBB</c> for <see cref="TerminalColourKind.Rgb"/>, 0 for the default.</summary>
    public int Value { get; }

    /// <summary>The red part of an RGB colour.</summary>
    public byte Red => (byte)(Value >> 16);

    /// <summary>The green part of an RGB colour.</summary>
    public byte Green => (byte)(Value >> 8);

    /// <summary>The blue part of an RGB colour.</summary>
    public byte Blue => (byte)Value;

    /// <summary>An ANSI palette colour.</summary>
    /// <param name="index">The palette index, 0 to 255.</param>
    /// <returns>The colour.</returns>
    public static TerminalColour FromAnsi(byte index) => new(TerminalColourKind.Ansi, index);

    /// <summary>A 24-bit colour.</summary>
    /// <param name="red">Red, 0 to 255.</param>
    /// <param name="green">Green, 0 to 255.</param>
    /// <param name="blue">Blue, 0 to 255.</param>
    /// <returns>The colour.</returns>
    public static TerminalColour FromRgb(byte red, byte green, byte blue) => new(TerminalColourKind.Rgb, (red << 16) | (green << 8) | blue);
}
