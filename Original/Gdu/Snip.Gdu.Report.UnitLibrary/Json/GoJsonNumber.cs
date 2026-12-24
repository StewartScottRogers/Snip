using System.Globalization;

namespace Snip.Gdu.Report.Json;

/// <summary>A JSON number kept as its literal, as Go's json.Number keeps it, read the way gdu's import reads it.</summary>
/// <param name="Literal">The number as written.</param>
public sealed record GoJsonNumber(string Literal)
{
    /// <summary>Reads the number as a float64, as json.Number.Float64 does: a value out of range is not read.</summary>
    /// <param name="value">The number.</param>
    /// <returns>Whether the number was read.</returns>
    public bool TryGetFloat(out double value) =>
        double.TryParse(Literal, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);

    /// <summary>Reads the number as gdu's jsonUint does: an unsigned integer, else a float that is not negative, truncated.</summary>
    /// <param name="value">The number.</param>
    /// <returns>Whether the number was read.</returns>
    public bool TryGetUnsigned(out ulong value)
    {
        if (ulong.TryParse(Literal, NumberStyles.None, CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        bool read = TryGetFloat(out double number) && number >= 0;
        value = read ? (ulong)number : 0;
        return read;
    }

    /// <summary>Converts a float64 to int64 the way gdu's import does, truncating toward zero.</summary>
    /// <param name="value">The float.</param>
    /// <returns>The integer, or the smallest int64 for any float out of its range, as Go gives on an x64 processor.</returns>
    public static long Truncate(double value) => value is >= long.MinValue and < -(double)long.MinValue ? (long)value : long.MinValue;
}
