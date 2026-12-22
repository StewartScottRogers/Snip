namespace Snip.Gdu.Tui.Screen;

/// <summary>A foreground or background colour; the default value is the terminal's own.</summary>
/// <param name="Kind">How the colour is named.</param>
/// <param name="Value">The palette entry (0-255) or <c>0xRRGGBB</c>; 0 for the terminal's own.</param>
internal readonly record struct TerminalColour(TerminalColourKind Kind, int Value)
{
    /// <summary>An entry of the 256-colour palette.</summary>
    /// <param name="entry">0 to 255.</param>
    public static TerminalColour Palette(int entry) => new(TerminalColourKind.Palette, entry);

    /// <summary>A red, green and blue value.</summary>
    /// <param name="value"><c>0xRRGGBB</c>.</param>
    public static TerminalColour Rgb(int value) => new(TerminalColourKind.Rgb, value);
}
