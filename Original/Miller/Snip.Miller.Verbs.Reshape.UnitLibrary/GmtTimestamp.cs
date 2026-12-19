using System.Globalization;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// Writes an instant as Miller's <c>sec2gmt</c> does, Go's <c>%04d-%02d-%02dT%02d:%02d:%02dZ</c> with
/// 0 to 9 decimal places of seconds, truncated, on the proleptic Gregorian calendar for any year a
/// 64-bit count of seconds reaches (year 0, negative years and years past 9999 included).
/// </summary>
internal static class GmtTimestamp
{
    private const long SecondsPerDay = 86_400;
    private const long NanosecondsPerSecond = 1_000_000_000;

    /// <summary>Writes the instant <paramref name="epochNanoseconds"/> nanoseconds after the epoch.</summary>
    /// <param name="epochNanoseconds">Nanoseconds since 1970-01-01T00:00:00Z; negative is before it.</param>
    /// <param name="decimalPlaces">Decimal places of seconds, 0 to 9.</param>
    /// <returns>The timestamp.</returns>
    public static string FromEpochNanoseconds(long epochNanoseconds, int decimalPlaces) =>
        Format(FloorDivide(epochNanoseconds, NanosecondsPerSecond), FloorModulo(epochNanoseconds, NanosecondsPerSecond), decimalPlaces);

    /// <summary>
    /// Writes the instant <paramref name="epochSeconds"/> seconds after the epoch as Go's
    /// <c>lib.Sec2GMT</c> does: whole seconds rounded down, the fraction left truncated to nanoseconds.
    /// </summary>
    /// <param name="epochSeconds">Seconds since the epoch.</param>
    /// <param name="decimalPlaces">Decimal places of seconds, 0 to 9.</param>
    /// <returns>The timestamp.</returns>
    public static string FromEpochSeconds(double epochSeconds, int decimalPlaces)
    {
        double whole = Math.Floor(epochSeconds);
        return Format((long)whole, (long)((epochSeconds - whole) * 1e9), decimalPlaces);
    }

    private static string Format(long epochSeconds, long nanosecond, int decimalPlaces)
    {
        long epochDays = FloorDivide(epochSeconds, SecondsPerDay);
        long secondOfDay = epochSeconds - (epochDays * SecondsPerDay);
        (long year, long month, long day) = CivilFromDays(epochDays);
        string text = Year(year) + "-" + Pad(month, 2) + "-" + Pad(day, 2) + "T" +
            Pad(secondOfDay / 3600, 2) + ":" + Pad(secondOfDay / 60 % 60, 2) + ":" + Pad(secondOfDay % 60, 2);
        return text + Fraction(nanosecond, decimalPlaces) + "Z";
    }

    private static string Fraction(long nanosecond, int decimalPlaces)
    {
        if (decimalPlaces == 0)
        {
            return string.Empty;
        }

        long divisor = (long)Math.Pow(10, 9 - decimalPlaces);
        return "." + Pad(nanosecond / divisor, decimalPlaces);
    }

    private static string Year(long year) => year < 0 ? "-" + Pad(-year, 3) : Pad(year, 4);

    private static string Pad(long value, int width) => value.ToString(CultureInfo.InvariantCulture).PadLeft(width, '0');

    private static (long Year, long Month, long Day) CivilFromDays(long epochDays)
    {
        long shifted = epochDays + 719_468;
        long era = FloorDivide(shifted, 146_097);
        long dayOfEra = shifted - (era * 146_097);
        long yearOfEra = (dayOfEra - (dayOfEra / 1460) + (dayOfEra / 36_524) - (dayOfEra / 146_096)) / 365;
        long dayOfYear = dayOfEra - ((365 * yearOfEra) + (yearOfEra / 4) - (yearOfEra / 100));
        long monthIndex = ((5 * dayOfYear) + 2) / 153;
        long day = dayOfYear - (((153 * monthIndex) + 2) / 5) + 1;
        long month = monthIndex < 10 ? monthIndex + 3 : monthIndex - 9;
        return (yearOfEra + (era * 400) + (month <= 2 ? 1 : 0), month, day);
    }

    private static long FloorDivide(long dividend, long divisor)
    {
        long quotient = dividend / divisor;
        return dividend % divisor < 0 ? quotient - 1 : quotient;
    }

    private static long FloorModulo(long dividend, long divisor) => dividend - (FloorDivide(dividend, divisor) * divisor);
}
