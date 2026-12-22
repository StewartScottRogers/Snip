namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>A time value while its modifiers are applied, left to right (<c>lang_datefunc.html</c> section 3).</summary>
/// <param name="Instant">
/// Milliseconds on the <see cref="SqlJulianDay"/> scale. It may leave the valid range between two modifiers:
/// <c>date('9999-12-31','+1 days','-1 days')</c> is <c>9999-12-31</c> (observed, sqlite3 3.50.4).
/// </param>
internal sealed record SqlTimeValue(long Instant)
{
    /// <summary>The parts as written, or null once a shift has moved the instant away from them.</summary>
    internal SqlCivilTime? Written { get; init; }

    /// <summary>
    /// True while <see cref="Written"/> is a time without a date: the date shown is then read from the instant, though
    /// <c>start of day</c> and its kin start from 2000-01-01.
    /// </summary>
    internal bool IsTimeAlone { get; init; }

    /// <summary>
    /// The milliseconds a time zone suffix moved <see cref="Instant"/> away from <see cref="Written"/>, which only a time
    /// alone keeps. <c>start of day</c> and <c>weekday N</c> read the written parts and so drop the zone:
    /// <c>datetime('01:00+02:00','start of day')</c> is <c>2000-01-01 00:00:00</c> (observed, sqlite3 3.50.4).
    /// </summary>
    internal long ZoneShift { get; init; }

    /// <summary>
    /// How many days the last month or year shift, or the date as written, ran past its month's end: what <c>floor</c>
    /// takes back.
    /// </summary>
    internal int DaysPastMonthEnd { get; init; }

    /// <summary>What time zone the value is known to be in.</summary>
    internal SqlTimeZoneKnowledge Zone { get; init; }

    /// <summary>True once <c>subsec</c> or <c>subsecond</c> asked for milliseconds.</summary>
    internal bool ShowsMilliseconds { get; init; }

    /// <summary>The parts: as written, or those of the instant. Only for a value with a <see cref="HasCivilTime"/>.</summary>
    internal SqlCivilTime Civil => Written ?? SqlCivilTime.Of(Instant);

    /// <summary>True when the value has parts: written ones, or an instant in the valid range to read them from.</summary>
    internal bool HasCivilTime => Written is not null || SqlJulianDay.IsInRange(Instant);

    /// <summary>A value at the instant of <paramref name="written"/>, which it keeps.</summary>
    internal static SqlTimeValue At(SqlCivilTime written) =>
        new(written.Instant) { Written = written, DaysPastMonthEnd = written.DaysPastMonthEnd };

    /// <summary>This value moved by an amount of time; the written parts no longer hold.</summary>
    internal SqlTimeValue Shift(long milliseconds) => WithoutWritten(Instant + milliseconds);

    /// <summary>
    /// This value at another instant, without written parts. A zone kept beside them has now been applied, which makes
    /// the value known to be UTC.
    /// </summary>
    internal SqlTimeValue WithoutWritten(long instant) => this with
    {
        Instant = instant,
        Written = null,
        IsTimeAlone = false,
        ZoneShift = 0,
        Zone = ZoneShift == 0 ? Zone : SqlTimeZoneKnowledge.Utc,
    };

    /// <summary>This value at other parts, which it keeps, without the zone beside the old ones.</summary>
    internal SqlTimeValue MoveTo(SqlCivilTime civil) =>
        this with { Instant = civil.Instant, Written = civil, IsTimeAlone = false, ZoneShift = 0 };

    /// <summary>This value with its date read from the instant, the time as written unless a zone moved it.</summary>
    internal SqlTimeValue WithDateOfInstant()
    {
        if (ZoneShift != 0)
        {
            return Shift(0);
        }

        (int year, int month, int day) = SqlJulianDay.DateOf(Instant);
        return this with { Written = Civil with { Year = year, Month = month, Day = day }, IsTimeAlone = false };
    }
}
