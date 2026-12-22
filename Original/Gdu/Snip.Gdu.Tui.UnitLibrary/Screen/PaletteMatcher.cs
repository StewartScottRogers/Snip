namespace Snip.Gdu.Tui.Screen;

/// <summary>Finds the palette entry nearest a colour, as tcell's <c>FindColor</c> does: by distance in CIE L*a*b* (CIE76).</summary>
internal static class PaletteMatcher
{
    /// <summary>The palette entry of black.</summary>
    public const int Black = 0;

    /// <summary>The palette entry of white.</summary>
    public const int White = 15;

    private static readonly int[] SystemColours =
    [
        0x000000, 0x800000, 0x008000, 0x808000, 0x000080, 0x800080, 0x008080, 0xC0C0C0,
        0x808080, 0xFF0000, 0x00FF00, 0xFFFF00, 0x0000FF, 0xFF00FF, 0x00FFFF, 0xFFFFFF,
    ];

    private static readonly int[] CubeLevels = [0x00, 0x5F, 0x87, 0xAF, 0xD7, 0xFF];

    /// <summary>The nearest of the 256 entries; the lowest of equals.</summary>
    /// <param name="rgb"><c>0xRRGGBB</c>.</param>
    /// <returns>0 to 255.</returns>
    public static int Nearest(int rgb) => Nearest(rgb, Enumerable.Range(0, 256));

    /// <summary>Whether a colour is nearer black than white.</summary>
    /// <param name="colour">A palette entry or a red, green and blue value.</param>
    public static bool IsNearerBlack(TerminalColour colour) =>
        Nearest(colour.Kind == TerminalColourKind.Palette ? RgbOf(colour.Value) : colour.Value, [Black, White]) == Black;

    /// <summary>The red, green and blue value xterm gives a palette entry.</summary>
    /// <param name="entry">0 to 255.</param>
    /// <returns><c>0xRRGGBB</c>.</returns>
    public static int RgbOf(int entry)
    {
        if (entry < 16)
        {
            return SystemColours[entry];
        }

        if (entry >= 232)
        {
            return (8 + ((entry - 232) * 10)) * 0x010101;
        }

        int cube = entry - 16;
        return (CubeLevels[cube / 36] << 16) | (CubeLevels[cube / 6 % 6] << 8) | CubeLevels[cube % 6];
    }

    private static int Nearest(int rgb, IEnumerable<int> entries)
    {
        (double L, double A, double B) wanted = ToLab(rgb);
        return entries.MinBy(entry =>
        {
            (double l, double a, double b) = ToLab(RgbOf(entry));
            return Square(l - wanted.L) + Square(a - wanted.A) + Square(b - wanted.B);
        });
    }

    private static (double L, double A, double B) ToLab(int rgb)
    {
        double red = Linear(rgb >> 16);
        double green = Linear((rgb >> 8) & 0xFF);
        double blue = Linear(rgb & 0xFF);
        double x = LabCurve(((0.4124564 * red) + (0.3575761 * green) + (0.1804375 * blue)) / 0.95047);
        double y = LabCurve((0.2126729 * red) + (0.7151522 * green) + (0.0721750 * blue));
        double z = LabCurve(((0.0193339 * red) + (0.1191920 * green) + (0.9503041 * blue)) / 1.08883);
        return ((1.16 * y) - 0.16, 5 * (x - y), 2 * (y - z));
    }

    private static double Linear(int channel)
    {
        double value = channel / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    private static double LabCurve(double value) =>
        value > 6.0 / 29.0 * 6.0 / 29.0 * 6.0 / 29.0 ? Math.Cbrt(value) : (value / 3.0 * 29.0 / 6.0 * 29.0 / 6.0) + (4.0 / 29.0);

    private static double Square(double value) => value * value;
}
