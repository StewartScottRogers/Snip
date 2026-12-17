using Snip.Eza.Render.Colours.Environment;
using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.Colours.Scale;

/// <summary>Colours the size and date cells of a long listing for eza's <c>--color-scale</c> and <c>--color-scale-mode</c>.</summary>
/// <param name="fields">The cells <c>--color-scale</c> names.</param>
/// <param name="mode">The <c>--color-scale-mode</c>.</param>
/// <param name="minimumLuminance">The gradient's starting lightness, from <see cref="MinimumLuminance.FromVariable"/>.</param>
/// <param name="scheme">The colours <c>LS_COLORS</c> and <c>EZA_COLORS</c> laid over the default theme.</param>
/// <remarks>
/// Measured on eza 0.23.5 (ADR-0066). A value's position is <c>(value - smallest) / (largest - smallest)</c> over the listing, or 1
/// when every value is the same. Size, gradient: the whole cell, number and unit, takes the magnitude's number key (<c>nb</c> to
/// <c>nt</c>) shaded. Size, fixed: the number takes its number key and the unit its unit key (<c>ub</c> to <c>ut</c>) when a colour
/// variable set that key, and otherwise <c>1;32</c> and <c>32</c>. Age, gradient: the date takes <c>da</c> shaded, 1 for the newest.
/// Age, fixed, or a cell <c>--color-scale</c> does not name: the theme's own style, unchanged.
/// </remarks>
public sealed class ColourScale(ColourScaleFields fields, ColourScaleMode mode, double minimumLuminance, ColourScheme scheme)
{
    private static readonly string[] NumberKeys = ["nb", "nk", "nm", "ng", "nt"];

    private static readonly string[] UnitKeys = ["ub", "uk", "um", "ug", "ut"];

    private static readonly AnsiStyle FixedNumber = new(AnsiAttributes.Bold, "32");

    private static readonly AnsiStyle FixedUnit = new(AnsiAttributes.None, "32");

    private readonly ColourScheme colours = scheme ?? throw new ArgumentNullException(nameof(scheme));

    /// <summary>Returns the styles of a size cell.</summary>
    /// <param name="magnitude">The power of the size's unit: 0 below a kilo, 1 kilo, 2 mega, 3 giga, 4 and above tera.</param>
    /// <param name="size">The entry's size.</param>
    /// <param name="smallest">The smallest size in the listing.</param>
    /// <param name="largest">The largest size in the listing.</param>
    /// <returns>The number's and the unit's styles.</returns>
    public SizeCellStyles SizeStyles(int magnitude, long size, long smallest, long largest)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(magnitude);
        int index = Math.Min(magnitude, NumberKeys.Length - 1);
        if (!fields.HasFlag(ColourScaleFields.Size))
        {
            return new SizeCellStyles(colours.Theme[NumberKeys[index]], colours.Theme[UnitKeys[index]]);
        }

        if (mode == ColourScaleMode.Fixed)
        {
            return new SizeCellStyles(FixedStyle(NumberKeys[index], FixedNumber), FixedStyle(UnitKeys[index], FixedUnit));
        }

        AnsiStyle shaded = OklabGradient.Shade(colours.Theme[NumberKeys[index]], Position(size, smallest, largest), minimumLuminance);
        return new SizeCellStyles(shaded, shaded);
    }

    /// <summary>Returns the style of a date cell.</summary>
    /// <param name="time">The entry's time, in any unit (such as ticks) shared by the other two arguments.</param>
    /// <param name="earliest">The earliest time in the listing.</param>
    /// <param name="latest">The latest time in the listing.</param>
    /// <returns>The date's style.</returns>
    public AnsiStyle DateStyle(long time, long earliest, long latest) =>
        fields.HasFlag(ColourScaleFields.Age) && mode == ColourScaleMode.Gradient
            ? OklabGradient.Shade(colours.Theme["da"], Position(time, earliest, latest), minimumLuminance)
            : colours.Theme["da"];

    private AnsiStyle FixedStyle(string key, AnsiStyle unset) => colours.SetsKey(key) ? colours.Theme[key] : unset;

    private static double Position(long value, long smallest, long largest) =>
        largest <= smallest ? 1 : Math.Clamp((value - (double)smallest) / (largest - (double)smallest), 0, 1);
}
