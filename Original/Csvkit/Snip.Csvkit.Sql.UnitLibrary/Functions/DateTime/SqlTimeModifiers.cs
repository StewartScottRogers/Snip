using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// Applies one modifier of <c>lang_datefunc.html</c> section 3 to a time value, all but those that say what a number
/// means (<see cref="SqlTimeNumber"/>). Names are read without regard to ASCII case and to the letter otherwise: an
/// extra space makes the result NULL (observed, sqlite3 3.50.4).
/// </summary>
internal static class SqlTimeModifiers
{
    private const string Weekday = "weekday ";

    private static readonly Dictionary<string, Func<SqlTimeValue, TimeProvider, SqlTimeValue?>> Named = new()
    {
        ["ceiling"] = (value, _) => value.Shift(0) with { DaysPastMonthEnd = 0 },
        ["floor"] = (value, _) => value.Shift(-value.DaysPastMonthEnd * SqlJulianDay.MillisecondsPerDay),
        ["start of day"] = (value, _) => StartOf(value, civil => civil),
        ["start of month"] = (value, _) => StartOf(value, civil => civil with { Day = 1 }),
        ["start of year"] = (value, _) => StartOf(value, civil => civil with { Month = 1, Day = 1 }),
        ["localtime"] = SqlLocalTime.ToLocal,
        ["utc"] = SqlLocalTime.ToUtc,
        ["subsec"] = (value, _) => value with { ShowsMilliseconds = true },
        ["subsecond"] = (value, _) => value with { ShowsMilliseconds = true },
    };

    /// <summary>True for the lower-case name of the modifier that shows milliseconds.</summary>
    internal static bool IsSubsecond(string modifier) => modifier is "subsec" or "subsecond";

    /// <summary>Applies a modifier.</summary>
    /// <param name="value">The value to its left.</param>
    /// <param name="modifier">The modifier, in lower case.</param>
    /// <param name="clock">The clock whose time zone is local.</param>
    /// <returns>The new value, or null when the text is no modifier or the value cannot take it.</returns>
    internal static SqlTimeValue? Apply(SqlTimeValue value, string modifier, TimeProvider clock)
    {
        if (Named.TryGetValue(modifier, out Func<SqlTimeValue, TimeProvider, SqlTimeValue?>? apply))
        {
            return apply(value, clock);
        }

        if (modifier.StartsWith(Weekday, StringComparison.Ordinal))
        {
            return AdvanceToWeekday(value, modifier[Weekday.Length..]);
        }

        return modifier.Length == 0
            ? null
            : SqlTimeShift.AddAmount(value, modifier) ?? SqlTimeShift.AddDate(value, modifier) ?? SqlTimeShift.AddTime(value, modifier);
    }

    /// <summary>Midnight on a date made from the value's own.</summary>
    private static SqlTimeValue? StartOf(SqlTimeValue value, Func<SqlCivilTime, SqlCivilTime> chooseDate) =>
        value.HasCivilTime
            ? value.MoveTo(chooseDate(value.Civil) with { Hour = 0, Minute = 0, Second = 0 })
            : null;

    /// <summary>Moves forward to the next day of the week numbered 0 (Sunday) to 6, or not at all when it is that day.</summary>
    private static SqlTimeValue? AdvanceToWeekday(SqlTimeValue value, string number)
    {
        if (ReadWeekday(number) is not { } weekday || !SqlJulianDay.IsInRange(value.Instant))
        {
            return null;
        }

        SqlTimeValue written = value with { Instant = value.Instant - value.ZoneShift, ZoneShift = 0 };
        int days = (weekday - SqlJulianDay.DayOfWeek(written.Instant) + 7) % 7;
        return written.Shift(days * SqlJulianDay.MillisecondsPerDay);
    }

    /// <summary>A whole number from 0 to 6, written in any way a number can be, or null.</summary>
    private static int? ReadWeekday(string text)
    {
        double number = SqlTimeNumber.Read(SqlValue.FromText(text)) ?? -1;
        int weekday = (int)Math.Clamp(number, -1, 7);
        return weekday == number && weekday is >= 0 and < 7 ? weekday : null;
    }
}
