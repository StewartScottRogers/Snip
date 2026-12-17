namespace Snip.Csvkit.Agate.Types.Strptime;

/// <summary>
/// What CPython 3.14's <c>_strptime</c> returns (<c>Lib/_strptime.py</c> lines 775-777): the time
/// tuple <c>(year, month, day, hour, minute, second, weekday, julian, tz, tzname, gmtoff)</c>, then
/// <c>fraction</c> and <c>gmtoff_fraction</c>.
/// </summary>
/// <param name="Year">The year; 1900 when no year was parsed.</param>
/// <param name="Month">The month.</param>
/// <param name="Day">The day of the month.</param>
/// <param name="Hour">The hour, 0 to 23.</param>
/// <param name="Minute">The minute.</param>
/// <param name="Second">The second, 0 to 61.</param>
/// <param name="Weekday">The weekday, Monday 0.</param>
/// <param name="Julian">The day of the year.</param>
/// <param name="Tz">-1, or the index of the <c>timezone</c> set <c>%Z</c> matched.</param>
/// <param name="TzName">The text <c>%Z</c> matched, or <see langword="null"/>.</param>
/// <param name="GmtOffset">The <c>%z</c> offset in seconds, or <see langword="null"/>.</param>
/// <param name="Fraction">The <c>%f</c> microseconds.</param>
/// <param name="GmtOffsetFraction">The <c>%z</c> offset's microseconds, signed as the offset.</param>
public sealed record StrptimeResult(
    int Year,
    int Month,
    int Day,
    int Hour,
    int Minute,
    int Second,
    int Weekday,
    int Julian,
    int Tz,
    string? TzName,
    int? GmtOffset,
    int Fraction,
    int GmtOffsetFraction);
