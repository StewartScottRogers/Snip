using Snip.Csvkit.Sql.Functions.Scalar;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// Reads the arguments the date and time functions share (<c>lang_datefunc.html</c> sections 2 and 3): a time value, or
/// none for <c>now</c>, then modifiers applied left to right. Anything NULL, unreadable or outside -4713-11-24 12:00 to
/// the end of 9999 makes the result NULL. Text ends at a NUL character (observed, sqlite3 3.50.4).
/// </summary>
/// <param name="clock">The clock <see cref="ClockTime"/> reads, and the time zone that is local.</param>
internal sealed class SqlTimeArguments(TimeProvider clock)
{
    private const string JulianDay = "julianday";

    /// <summary>The clock's time, <c>now</c> for a call outside a statement.</summary>
    internal DateTimeOffset ClockTime => clock.GetUtcNow();

    /// <summary>
    /// Reads a time value and its modifiers. With no modifiers a day after the 28th, and always the date of a time written
    /// alone, is read again from the instant, though the time stays as written: <c>datetime('2023-02-30 24:30')</c> is
    /// <c>2023-03-03 24:30:00</c>, and <c>date('2023-02-31','subsec')</c> is <c>2023-02-31</c> (observed, sqlite3 3.50.4).
    /// </summary>
    /// <param name="arguments">The function's arguments.</param>
    /// <param name="first">The index of the time value.</param>
    /// <param name="now">The instant <c>now</c>, a missing time value and <c>subsec</c> first are.</param>
    /// <returns>The time, in the valid range, or null.</returns>
    internal SqlTimeValue? Read(IReadOnlyList<SqlValue> arguments, int first, DateTimeOffset now)
    {
        if (arguments.Count <= first)
        {
            return At(now);
        }

        if (SqlScalarArguments.AnyNull(arguments))
        {
            return null;
        }

        string[] modifiers = [.. arguments.Skip(first + 1).Select(argument => SqlAsciiCase.ToLower(TextOf(argument)))];
        SqlTimeValue? value = ApplyAll(modifiers, arguments[first], now);
        return value is not null && SqlJulianDay.IsInRange(value.Instant) ? WithShownDate(value, modifiers.Length == 0) : null;
    }

    /// <summary>
    /// Whether reading a time value and its modifiers reaches <c>now</c>, a missing time value, <c>subsec</c> first,
    /// <c>localtime</c> or <c>utc</c>. Observed, sqlite3 3.50.4: what is to the right of one of them does not matter, and one
    /// to the right of a NULL or of what makes no time is not reached.
    /// </summary>
    /// <param name="arguments">The function's arguments.</param>
    /// <param name="first">The index of the time value.</param>
    internal bool ReadsClock(IReadOnlyList<SqlValue> arguments, int first)
    {
        string[] texts = [.. arguments.Skip(first).TakeWhile(argument => !argument.IsNull).Select(argument => SqlAsciiCase.ToLower(TextOf(argument)))];
        return arguments.Count <= first || IsNow(texts.FirstOrDefault()) || ReadsTimeZone(arguments, first, texts);
    }

    // Up to the first modifier that needs the local time zone there must be a time.
    private bool ReadsTimeZone(IReadOnlyList<SqlValue> arguments, int first, string[] texts)
    {
        int zone = Array.FindIndex(texts, IsTimeZone);
        return zone > 0 && Read([.. arguments.Skip(first).Take(zone)], 0, default) is not null;
    }

    private static bool IsTimeZone(string modifier) => modifier is "localtime" or "utc";

    private static bool IsNow(string? timeValue) => timeValue is not null && (timeValue == "now" || SqlTimeModifiers.IsSubsecond(timeValue));

    /// <summary>A value's text, up to its first NUL character.</summary>
    internal static string TextOf(SqlValue value) => SqlScalarArguments.ToText(value).Split('\0')[0];

    private static SqlTimeValue WithShownDate(SqlTimeValue value, bool isUnmodified)
    {
        bool isPastEveryFebruary = value.Written?.Day > 28;
        return value.IsTimeAlone || (isUnmodified && isPastEveryFebruary) ? value.WithDateOfInstant() : value;
    }

    private SqlTimeValue? ApplyAll(string[] modifiers, SqlValue timeValue, DateTimeOffset now)
    {
        bool hasMeaning = modifiers.Length > 0 && SqlTimeNumber.IsMeaning(modifiers[0]);
        SqlTimeValue? value = ReadTimeValue(timeValue, hasMeaning ? modifiers[0] : null, now);
        foreach (string modifier in modifiers.Skip(hasMeaning ? 1 : 0))
        {
            value = value is null ? null : SqlTimeModifiers.Apply(value, modifier, clock);
        }

        return value;
    }

    /// <summary>The time value itself; a <paramref name="meaning"/> other than <c>auto</c> takes only a number.</summary>
    private static SqlTimeValue? ReadTimeValue(SqlValue argument, string? meaning, DateTimeOffset now)
    {
        double? number = ReadNumber(argument);
        if (number.HasValue)
        {
            return SqlTimeNumber.At(number.Value, meaning ?? JulianDay);
        }

        return AcceptsText(meaning) ? ReadText(TextOf(argument), now) : null;
    }

    private static double? ReadNumber(SqlValue argument) =>
        SqlTimeNumber.Read(argument.IsNumeric ? argument : SqlValue.FromText(TextOf(argument)));

    private static bool AcceptsText(string? meaning) => meaning is null or "auto";

    private static SqlTimeValue? ReadText(string text, DateTimeOffset now)
    {
        string name = SqlAsciiCase.ToLower(text);
        if (SqlTimeModifiers.IsSubsecond(name))
        {
            return At(now) with { ShowsMilliseconds = true };
        }

        return name == "now" ? At(now) : SqlTimeText.ReadDate(text) ?? SqlTimeText.ReadTime(text);
    }

    private static SqlTimeValue At(DateTimeOffset time) =>
        new(time.ToUnixTimeMilliseconds() + SqlJulianDay.UnixEpoch) { Zone = SqlTimeZoneKnowledge.Utc };
}
