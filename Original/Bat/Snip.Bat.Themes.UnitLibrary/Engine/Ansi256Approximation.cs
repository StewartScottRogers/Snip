namespace Snip.Bat.Themes.Engine;

/// <summary>Approximates a 24-bit colour by an entry of the 256-colour palette's 6×6×6 cube or 24-step grey ramp (indices 16 to 255), for bat's 8-bit output.</summary>
/// <remarks>bat uses the <c>ansi_colours</c> crate, which is LGPL and was not read (ADR-0003). This is an independent approximation: the nearest entry by luminance-weighted (Rec. 709) squared distance in sRGB, the lowest index winning a tie. It agrees with bat 0.27.0 on 644 of 829 colours measured; exact agreement is follow-up work (ADR-0049).</remarks>
public static class Ansi256Approximation
{
    private static readonly byte[] CubeLevels = [0, 95, 135, 175, 215, 255];

    /// <summary>Gets the palette index nearest a colour.</summary>
    /// <param name="red">The red component.</param>
    /// <param name="green">The green component.</param>
    /// <param name="blue">The blue component.</param>
    /// <returns>The index, 16 to 255.</returns>
    public static byte FromRgb(byte red, byte green, byte blue)
    {
        int best = 16;
        long bestDistance = long.MaxValue;
        for (int index = 16; index < 256; index++)
        {
            (int r, int g, int b) = PaletteColour(index);
            long distance = (2126L * Square(red - r)) + (7152L * Square(green - g)) + (722L * Square(blue - b));
            if (distance < bestDistance)
            {
                best = index;
                bestDistance = distance;
            }
        }

        return (byte)best;
    }

    /// <summary>Gets the colour of a palette entry from 16 to 255, as xterm defines it.</summary>
    /// <param name="index">The index, 16 to 255.</param>
    /// <returns>The entry's red, green and blue.</returns>
    public static (int Red, int Green, int Blue) PaletteColour(int index)
    {
        if (index >= 232)
        {
            int grey = 8 + (10 * (index - 232));
            return (grey, grey, grey);
        }

        int cube = index - 16;
        return (CubeLevels[cube / 36], CubeLevels[cube / 6 % 6], CubeLevels[cube % 6]);
    }

    private static long Square(int value) => (long)value * value;
}
