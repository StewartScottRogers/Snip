using System.Collections.Frozen;
using System.Globalization;
using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.Colours.Scale;

/// <summary>Shades a style's foreground for <c>--color-scale-mode=gradient</c>, as eza 0.23.5 does (ADR-0068).</summary>
/// <remarks>
/// Worked out from the pinned binary's output: the foreground's colour is read as linear RGB, taken to Oklab, given the lightness
/// <c>min + (1 - min) * e^(-4 * (1 - position))</c> clamped to 0..1 with its <c>a</c> and <c>b</c> kept, and taken back to sRGB
/// with each channel clamped to 0..1 and rounded to a byte. The base colours: red, green, yellow, blue and cyan (normal or bright)
/// are their full-intensity primaries, purple is half intensity (0.5, 0, 0.5), a 24-bit colour is its own bytes over 255, and
/// every other colour (black, white, bright black and white, 256-colour indexes) has no hue, so it shades to grey.
/// </remarks>
public static class OklabGradient
{
    private static readonly FrozenDictionary<string, (double Red, double Green, double Blue)> NamedColours =
        new Dictionary<string, (double Red, double Green, double Blue)>(StringComparer.Ordinal)
        {
            ["31"] = (1, 0, 0),
            ["91"] = (1, 0, 0),
            ["32"] = (0, 1, 0),
            ["92"] = (0, 1, 0),
            ["33"] = (1, 1, 0),
            ["93"] = (1, 1, 0),
            ["34"] = (0, 0, 1),
            ["94"] = (0, 0, 1),
            ["35"] = (0.5, 0, 0.5),
            ["95"] = (0.5, 0, 0.5),
            ["36"] = (0, 1, 1),
            ["96"] = (0, 1, 1),
        }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>Returns <paramref name="style"/> with its foreground replaced by the shaded 24-bit colour; a style with no foreground is returned as it is.</summary>
    /// <param name="style">The style to shade; its attributes and background are kept.</param>
    /// <param name="position">Where the value falls in the listing's range, 0 for the smallest or oldest and 1 for the largest or newest.</param>
    /// <param name="minimumLuminance">The lightness at position 0 before the curve, from <see cref="MinimumLuminance"/>.</param>
    /// <returns>The shaded style.</returns>
    public static AnsiStyle Shade(AnsiStyle style, double position, double minimumLuminance)
    {
        ArgumentNullException.ThrowIfNull(style);
        if (style.Foreground is null)
        {
            return style;
        }

        (double red, double green, double blue) = BaseColour(style.Foreground);
        (_, double a, double b) = ToOklab(red, green, blue);
        double lightness = Math.Clamp(minimumLuminance + ((1 - minimumLuminance) * Math.Exp(-4 * (1 - position))), 0, 1);
        return style with { Foreground = "38;2;" + ToSrgbBytes(lightness, a, b) };
    }

    /// <summary>Returns the linear RGB colour eza shades from for an SGR foreground (<c>31</c>, <c>95</c>, <c>38;5;n</c>, <c>38;2;r;g;b</c>).</summary>
    /// <param name="foreground">The foreground's SGR parameters.</param>
    /// <returns>The colour's channels, each from 0 to 1.</returns>
    internal static (double Red, double Green, double Blue) BaseColour(string foreground)
    {
        if (foreground.StartsWith("38;2;", StringComparison.Ordinal))
        {
            string[] codes = foreground.Split(';');
            return (Channel(codes[2]), Channel(codes[3]), Channel(codes[4]));
        }

        return NamedColours.GetValueOrDefault(foreground);
    }

    private static double Channel(string code) => int.Parse(code, NumberStyles.None, CultureInfo.InvariantCulture) / 255.0;

    private static (double L, double A, double B) ToOklab(double red, double green, double blue)
    {
        double l = Math.Cbrt((0.4122214708 * red) + (0.5363325363 * green) + (0.0514459929 * blue));
        double m = Math.Cbrt((0.2119034982 * red) + (0.6806995451 * green) + (0.1073969566 * blue));
        double s = Math.Cbrt((0.0883024619 * red) + (0.2817188376 * green) + (0.6299787005 * blue));
        return (
            (0.2104542553 * l) + (0.7936177850 * m) - (0.0040720468 * s),
            (1.9779984951 * l) - (2.4285922050 * m) + (0.4505937099 * s),
            (0.0259040371 * l) + (0.7827717662 * m) - (0.8086757660 * s));
    }

    private static string ToSrgbBytes(double lightness, double a, double b)
    {
        double l = Math.Pow(lightness + (0.3963377774 * a) + (0.2158037573 * b), 3);
        double m = Math.Pow(lightness - (0.1055613458 * a) - (0.0638541728 * b), 3);
        double s = Math.Pow(lightness - (0.0894841775 * a) - (1.2914855480 * b), 3);
        int red = ToByte((4.0767416621 * l) - (3.3077115913 * m) + (0.2309699292 * s));
        int green = ToByte((-1.2684380046 * l) + (2.6097574011 * m) - (0.3413193965 * s));
        int blue = ToByte((-0.0041960863 * l) - (0.7034186147 * m) + (1.7076147010 * s));
        return string.Create(CultureInfo.InvariantCulture, $"{red};{green};{blue}");
    }

    private static int ToByte(double linear)
    {
        double clamped = Math.Clamp(linear, 0, 1);
        double encoded = clamped <= 0.0031308 ? 12.92 * clamped : (1.055 * Math.Pow(clamped, 1 / 2.4)) - 0.055;
        return (int)Math.Round(encoded * 255, MidpointRounding.AwayFromZero);
    }
}
