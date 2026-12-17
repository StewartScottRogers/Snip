using System.Globalization;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.IsoDate;

/// <summary>isodate 0.7.2's <c>isodatetime.py</c>: <c>parse_datetime</c>, which agate's <c>DateTime.cast</c> falls back to.</summary>
public static class IsoDateTime
{
    private const long SecondsPerDay = 86_400;

    /// <summary>
    /// Ports <c>parse_datetime</c> (<c>isodatetime.py</c> lines 16-34): splits the string at its one
    /// <c>T</c>, parses the date with <c>parse_date</c> and the time with <c>parse_time</c>, and
    /// combines them with <c>datetime.combine</c>.
    /// </summary>
    /// <param name="datetimestring">The ISO 8601 date and time.</param>
    /// <returns>The date and time, aware when the time has a zone designator.</returns>
    /// <exception cref="Iso8601Error">There is not exactly one <c>T</c>, or the date or time is not recognised.</exception>
    /// <exception cref="PythonException">
    /// <c>ValueError</c> when <c>date()</c> or <c>time()</c> refuses a part, or when the offset is a day or
    /// more, which Python raises on the offset's first use (<c>call_utcoffset</c>); <c>OverflowError</c>
    /// when a week or ordinal date leaves years 1 to 9999.
    /// </exception>
    public static PythonDateTime ParseDateTime(string datetimestring)
    {
        ArgumentNullException.ThrowIfNull(datetimestring);
        string[] parts = datetimestring.Split('T');
        if (parts.Length != 2)
        {
            throw new Iso8601Error("ISO 8601 time designator 'T' missing. Unable to parse datetime string " + PythonText.Repr(datetimestring));
        }

        PythonDate tmpdate = IsoDates.ParseDate(parts[0]);
        IsoTimeOfDay tmptime = IsoTime.ParseTime(parts[1]);
        DateTime combined = tmpdate.Value.ToDateTime(new TimeOnly(tmptime.Hour, tmptime.Minute, tmptime.Second))
            .AddTicks(tmptime.Microsecond * (TimeSpan.TicksPerMillisecond / 1000));
        return new PythonDateTime(combined, CheckUtcOffset(tmptime.UtcOffset));
    }

    /// <summary>
    /// Ports <c>call_utcoffset</c>'s check (CPython 3.14 <c>Modules/_datetimemodule.c</c> lines 1516-1525):
    /// an offset must be strictly within a day either way.
    /// </summary>
    private static TimeSpan? CheckUtcOffset(TimeSpan? offset)
    {
        if (offset is not TimeSpan value || value.Duration() < TimeSpan.FromDays(1))
        {
            return offset;
        }

        long totalSeconds = (long)value.TotalSeconds;
        long days = (long)Math.Floor(totalSeconds / (double)SecondsPerDay);
        long seconds = totalSeconds - (days * SecondsPerDay);
        string repr = seconds == 0
            ? string.Create(CultureInfo.InvariantCulture, $"datetime.timedelta(days={days})")
            : string.Create(CultureInfo.InvariantCulture, $"datetime.timedelta(days={days}, seconds={seconds})");
        throw new PythonException("ValueError", "offset must be a timedelta strictly between -timedelta(hours=24) and timedelta(hours=24), not " + repr);
    }
}
