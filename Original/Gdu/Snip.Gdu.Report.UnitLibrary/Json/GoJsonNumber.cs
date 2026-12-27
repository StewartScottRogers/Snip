using System.Globalization;
using System.Runtime.InteropServices;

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
    /// <param name="architecture">The processor whose conversion of a float out of range is used.</param>
    /// <param name="value">The number.</param>
    /// <returns>Whether the number was read.</returns>
    public bool TryGetUnsigned(Architecture architecture, out ulong value)
    {
        if (ulong.TryParse(Literal, NumberStyles.None, CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        bool read = TryGetFloat(out double number) && number >= 0;
        value = read ? TruncateUnsigned(number, architecture) : 0;
        return read;
    }

    /// <summary>Converts a float64 to int64 the way gdu's import does, truncating toward zero.</summary>
    /// <param name="value">The float.</param>
    /// <param name="architecture">The processor whose conversion of a float out of range is used.</param>
    /// <returns>
    /// The integer. A float out of range gives, on arm64, the nearest int64, and on any other processor the
    /// smallest int64, as Go does on x64.
    /// </returns>
    public static long Truncate(double value, Architecture architecture) =>
        architecture == Architecture.Arm64 || value is >= long.MinValue and < -(double)long.MinValue ? (long)value : long.MinValue;

    // Past 64 bits arm64 gives the largest uint64, and Go on x64 gives 2^63.
    private static ulong TruncateUnsigned(double value, Architecture architecture) =>
        architecture != Architecture.Arm64 && value >= ulong.MaxValue ? 1UL << 63 : (ulong)value;
}
