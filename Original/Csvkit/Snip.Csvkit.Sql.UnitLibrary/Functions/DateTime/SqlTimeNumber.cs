using Snip.Csvkit.Sql.Functions.Numeric;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// A numeric time value (<c>lang_datefunc.html</c> section 2, format 12): a Julian day number, or a Unix timestamp when
/// the first modifier says so. <c>unixepoch</c>, <c>julianday</c> and <c>auto</c> work only as that first modifier
/// (section 3; observed, sqlite3 3.50.4: anywhere else the result is NULL).
/// </summary>
internal static class SqlTimeNumber
{
    private const double JulianDaysEnd = 5373484.5;
    private const double FirstTimestamp = -210_866_760_000;
    private const double LastTimestamp = 253_402_300_799;

    /// <summary>Reads a number, or a text that is a well-formed one.</summary>
    /// <returns>The number, or null.</returns>
    internal static double? Read(SqlValue value) =>
        SqlNumericArguments.TryReadNumber(value, out SqlValue? number) ? SqlNumericArguments.AsDouble(number!) : null;

    /// <summary>True for the lower-case name of a modifier that says what a number means.</summary>
    internal static bool IsMeaning(string modifier) => modifier is "unixepoch" or "julianday" or "auto";

    /// <summary>The time a number stands for.</summary>
    /// <param name="number">The number.</param>
    /// <param name="meaning"><c>unixepoch</c>, <c>julianday</c> or <c>auto</c>.</param>
    /// <returns>The value, or null when the number is out of range.</returns>
    internal static SqlTimeValue? At(double number, string meaning) => meaning switch
    {
        "julianday" => AtJulianDay(number),
        "unixepoch" => AtTimestamp(number),
        _ => number is >= 0 and < JulianDaysEnd ? AtJulianDay(number) : AtTimestamp(number),
    };

    private static SqlTimeValue? AtJulianDay(double days) =>
        days is >= 0 and < JulianDaysEnd ? new SqlTimeValue((long)((days * SqlJulianDay.MillisecondsPerDay) + 0.5)) : null;

    private static SqlTimeValue? AtTimestamp(double seconds)
    {
        double milliseconds = (seconds * SqlJulianDay.MillisecondsPerSecond) + SqlJulianDay.UnixEpoch;
        return milliseconds is >= 0 and < SqlJulianDay.End ? new SqlTimeValue((long)(milliseconds + 0.5)) : null;
    }
}
