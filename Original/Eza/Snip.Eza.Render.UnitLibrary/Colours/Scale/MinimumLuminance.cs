using System.Globalization;

namespace Snip.Eza.Render.Colours.Scale;

/// <summary>Reads <c>EZA_MIN_LUMINANCE</c>, the lightness the gradient of <c>--color-scale</c> starts from.</summary>
/// <remarks>
/// Measured on eza 0.23.5: a whole number from -100 to 100, with an optional sign and nothing else (<c>+60</c> and <c>060</c> are
/// 60), is that many hundredths; anything else (unset, empty, <c>abc</c>, <c>150</c>, <c>-150</c>, <c>60.5</c>, <c> 30</c>,
/// <c>60 </c>) is the default, 40.
/// </remarks>
public static class MinimumLuminance
{
    /// <summary>The lightness used when the variable is unset or not a whole number from -100 to 100: 0.4.</summary>
    public const double Default = 0.4;

    /// <summary>Reads the variable's value as a lightness from -1 to 1.</summary>
    /// <param name="value">The value of <c>EZA_MIN_LUMINANCE</c>, or <see langword="null"/> when it is unset.</param>
    /// <returns>The value in hundredths, or <see cref="Default"/>.</returns>
    public static double FromVariable(string? value) =>
        int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int percent) && percent is >= -100 and <= 100
            ? percent / 100.0
            : Default;
}
