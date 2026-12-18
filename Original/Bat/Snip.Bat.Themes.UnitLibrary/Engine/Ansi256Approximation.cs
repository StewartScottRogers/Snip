namespace Snip.Bat.Themes.Engine;

/// <summary>Approximates a 24-bit colour by an entry of the 256-colour palette's 6×6×6 cube or grey shades (indices 16 to 255), as bat 0.27.0 does for its 8-bit output.</summary>
/// <remarks>
/// bat uses the <c>ansi_colours</c> crate, which is LGPL and was not read (ADR-0003). This algorithm was found by measuring
/// bat 0.27.0 on every one of the 16,777,216 colours, and agrees with it on all of them (ADR-0052). It takes two candidates,
/// a cube entry chosen channel by channel and a grey shade chosen by luminance, and keeps the one nearer by the "redmean"
/// distance, the grey on a tie.
/// </remarks>
public static class Ansi256Approximation
{
    private const int TiesRoundUpFromLuminance = 118;

    private const int LuminanceRedWeight = 27873;

    private const int LuminanceGreenWeight = 93739;

    private const int LuminanceBlueWeight = 9461;

    private const int LuminanceWeightSum = LuminanceRedWeight + LuminanceGreenWeight + LuminanceBlueWeight;

    private static readonly byte[] CubeLevels = [0, 95, 135, 175, 215, 255];

    private static readonly byte[] RedCubeThresholds = [38, 115, 155, 196, 235];

    private static readonly byte[] GreenCubeThresholds = [36, 116, 154, 195, 235];

    private static readonly byte[] BlueCubeThresholds = [35, 115, 155, 195, 235];

    private static readonly byte[] GreyShades =
        [16, 232, 233, 234, 235, 236, 237, 238, 239, 240, 59, 241, 242, 243, 244, 102, 245, 246, 247, 248, 145, 249, 250, 251, 252, 188, 253, 254, 255, 231];

    /// <summary>Gets the palette index bat 0.27.0 writes for a colour.</summary>
    /// <param name="red">The red component.</param>
    /// <param name="green">The green component.</param>
    /// <param name="blue">The blue component.</param>
    /// <returns>The index, 16 to 255.</returns>
    public static byte FromRgb(byte red, byte green, byte blue)
    {
        byte cube = CubeCandidate(red, green, blue);
        byte grey = GreyCandidate(red, green, blue);
        return RedmeanDistance(red, green, blue, grey) <= RedmeanDistance(red, green, blue, cube) ? grey : cube;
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

    private static byte CubeCandidate(byte red, byte green, byte blue) =>
        (byte)(16 + (36 * CubeLevel(red, RedCubeThresholds)) + (6 * CubeLevel(green, GreenCubeThresholds)) + CubeLevel(blue, BlueCubeThresholds));

    private static int CubeLevel(byte value, byte[] thresholds)
    {
        int level = 0;
        while (level < thresholds.Length && value >= thresholds[level])
        {
            level++;
        }

        return level;
    }

    private static byte GreyCandidate(byte red, byte green, byte blue)
    {
        int luminance = Luminance(red, green, blue);
        byte nearest = GreyShades[0];
        int nearestDistance = int.MaxValue;
        foreach (byte shade in GreyShades)
        {
            int distance = Math.Abs(PaletteColour(shade).Red - luminance);
            if (distance < nearestDistance || (distance == nearestDistance && luminance >= TiesRoundUpFromLuminance))
            {
                nearest = shade;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    // The weights are within 0.0001 of Rec. 709's (0.2126, 0.7152, 0.0722); these exact integers reproduce every measured colour.
    private static int Luminance(byte red, byte green, byte blue)
    {
        int weighted = (LuminanceRedWeight * red) + (LuminanceGreenWeight * green) + (LuminanceBlueWeight * blue);
        return ((2 * weighted) + LuminanceWeightSum) / (2 * LuminanceWeightSum);
    }

    private static long RedmeanDistance(byte red, byte green, byte blue, byte index)
    {
        (int r, int g, int b) = PaletteColour(index);
        int redSum = red + r;
        return ((1024L + redSum) * Square(red - r)) + (2048L * Square(green - g)) + ((1534L - redSum) * Square(blue - b));
    }

    private static long Square(int value) => (long)value * value;
}
