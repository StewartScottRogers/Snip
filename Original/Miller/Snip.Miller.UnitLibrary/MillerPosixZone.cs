using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Miller;

/// <summary>
/// A POSIX <c>TZ</c> string, such as <c>EST5EDT,M3.2.0,M11.1.0</c>, which closes a tz database file and gives the zone's
/// offset and abbreviation after the file's last listed change, as Go's <c>time</c> package reads it.
/// </summary>
internal sealed class MillerPosixZone
{
    /// <summary>A file's closing string longer than this is not read.</summary>
    private const int LongestText = 256;

    private const long Hour = 3600;

    private const long Day = 24 * Hour;

    private const string ZoneName = "<[^>]+>|[^0-9,+<>-]{3,}";

    private const string Clock = @"[+-]?[0-9]{1,3}(:[0-9][0-9]?){0,2}";

    private const string Date = @"J[0-9]{1,3}|M[0-9][0-9]?\.[0-9]\.[0-9]|[0-9]{1,3}";

    private static readonly Regex Text = new(
        $@"\A(?<standard>{ZoneName})(?<standardOffset>{Clock})"
        + $@"((?<daylight>{ZoneName})(?<daylightOffset>{Clock})?"
        + $@"([,;](?<start>{Date})(/(?<startTime>{Clock}))?,(?<end>{Date})(/(?<endTime>{Clock}))?)?)?\z",
        RegexOptions.CultureInvariant);

    private readonly (long OffsetSeconds, string Abbreviation) standard;

    private readonly (long OffsetSeconds, string Abbreviation) daylight;

    private readonly (Change ToDaylight, Change ToStandard)? changes;

    private MillerPosixZone((long OffsetSeconds, string Abbreviation) standard)
    {
        this.standard = standard;
        this.daylight = standard;
    }

    private MillerPosixZone((long OffsetSeconds, string Abbreviation) standard, (long OffsetSeconds, string Abbreviation) daylight, (Change ToDaylight, Change ToStandard)? changes)
    {
        this.standard = standard;
        this.daylight = daylight;
        this.changes = changes;
    }

    /// <summary>Reads a string.</summary>
    /// <param name="text">The string.</param>
    /// <returns>The zone, or <see langword="null"/> when it is no such string.</returns>
    public static MillerPosixZone? Parse(string text)
    {
        Match match = text.Length <= LongestText ? Text.Match(text) : Match.Empty;
        if (!match.Success || OffsetOf(match.Groups["standardOffset"].Value) is not { } west)
        {
            return null;
        }

        (long, string) standard = (-west, NameOf(match.Groups["standard"]));
        return match.Groups["daylight"].Success ? WithDaylightTime(match, standard) : new MillerPosixZone(standard);
    }

    /// <summary>Gives the offset and abbreviation at an instant.</summary>
    /// <param name="epochSeconds">The instant, in seconds since the epoch, within the years 1 to 9999.</param>
    /// <returns>The offset in seconds east of UTC, and the abbreviation.</returns>
    public (long OffsetSeconds, string Abbreviation) At(long epochSeconds) =>
        this.changes is { } yearly && this.IsDaylightTime(yearly, epochSeconds) ? this.daylight : this.standard;

    private bool IsDaylightTime((Change ToDaylight, Change ToStandard) yearly, long epochSeconds)
    {
        int year = DateTime.UnixEpoch.AddSeconds(epochSeconds).Year;
        long start = yearly.ToDaylight.InstantIn(year, this.standard.OffsetSeconds);
        long end = yearly.ToStandard.InstantIn(year, this.daylight.OffsetSeconds);

        // South of the equator the year starts and ends in daylight time.
        return start <= end
            ? epochSeconds >= start && epochSeconds < end
            : epochSeconds >= start || epochSeconds < end;
    }

    private static MillerPosixZone? WithDaylightTime(Match match, (long OffsetSeconds, string Abbreviation) standard)
    {
        long? west = DaylightWestOf(match.Groups["daylightOffset"], standard.OffsetSeconds);
        (Change ToDaylight, Change ToStandard)? yearly = YearlyChangesOf(match);
        return west is { } offset && yearly is not null
            ? new MillerPosixZone(standard, (-offset, NameOf(match.Groups["daylight"])), yearly)
            : null;
    }

    /// <summary>Daylight time is an hour ahead of standard time when the string gives it no offset.</summary>
    private static long? DaylightWestOf(Group given, long standardOffsetSeconds) =>
        given.Success ? OffsetOf(given.Value) : -(standardOffsetSeconds + Hour);

    /// <summary>The two dates, which are those of the United States when the string gives none.</summary>
    private static (Change ToDaylight, Change ToStandard)? YearlyChangesOf(Match match)
    {
        bool hasDates = match.Groups["start"].Success;
        Change? start = ChangeOf(hasDates ? match.Groups["start"].Value : "M3.2.0", match.Groups["startTime"]);
        Change? end = ChangeOf(hasDates ? match.Groups["end"].Value : "M11.1.0", match.Groups["endTime"]);
        return start is { } first && end is { } second ? (first, second) : null;
    }

    private static string NameOf(Group group) => group.Value.Trim('<', '>');

    /// <summary>The seconds an offset or a time of day says, or <see langword="null"/> when a part is out of range.</summary>
    private static long? OffsetOf(string text)
    {
        string[] parts = text.TrimStart('+', '-').Split(':');
        int hours = Number(parts[0]);
        int minutes = PartOf(parts, 1);
        int seconds = PartOf(parts, 2);
        if (hours > 24 * 7 || Math.Max(minutes, seconds) > 59)
        {
            return null;
        }

        long total = (hours * Hour) + (minutes * 60) + seconds;
        return text.StartsWith('-') ? -total : total;
    }

    private static int PartOf(string[] parts, int index) => index < parts.Length ? Number(parts[index]) : 0;

    private static Change? ChangeOf(string date, Group time)
    {
        long? seconds = time.Success ? OffsetOf(time.Value) : 2 * Hour;
        return seconds is { } atTime ? ChangeOn(date, atTime) : null;
    }

    private static Change? ChangeOn(string date, long atTime) => date[0] switch
    {
        'M' => MonthChange(date[1..].Split('.'), atTime),
        'J' => JulianChange(Number(date[1..]), atTime),
        _ => DayOfYearChange(Number(date), atTime),
    };

    private static Change? JulianChange(int day, long atTime) => day is >= 1 and <= 365 ? new Change('J', 0, 0, day, atTime) : null;

    private static Change? DayOfYearChange(int day, long atTime) => day <= 365 ? new Change('0', 0, 0, day, atTime) : null;

    private static Change? MonthChange(string[] parts, long atTime)
    {
        int month = Number(parts[0]);
        int week = Number(parts[1]);
        int day = Number(parts[2]);
        return month is >= 1 and <= 12 && week is >= 1 and <= 5 && day <= 6 ? new Change('M', month, week, day, atTime) : null;
    }

    private static int Number(string digits) => int.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture);

    /// <summary>A yearly change: a month, week and weekday (<c>M</c>), a day that never counts 29 February (<c>J</c>), or a day of the year.</summary>
    private readonly record struct Change(char Kind, int Month, int Week, int DayNumber, long Time)
    {
        /// <summary>The instant of the change in a year, when clocks show the offset <paramref name="offsetBefore"/> until then.</summary>
        public long InstantIn(int year, long offsetBefore)
        {
            long yearStart = (long)(new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc) - DateTime.UnixEpoch).TotalSeconds;
            return yearStart + (this.DayIn(year) * Day) + this.Time - offsetBefore;
        }

        /// <summary>The day of the year, from 0.</summary>
        private int DayIn(int year) => this.Kind switch
        {
            'J' => this.DayNumber - 1 + (DateTime.IsLeapYear(year) && this.DayNumber >= 60 ? 1 : 0),
            'M' => this.WeekdayOfMonthIn(year),
            _ => this.DayNumber,
        };

        private int WeekdayOfMonthIn(int year)
        {
            DateTime first = new(year, this.Month, 1);
            int day = (this.DayNumber - (int)first.DayOfWeek + 7) % 7;

            // Week 5 is the last such weekday of the month.
            day += 7 * Math.Min(this.Week - 1, (DateTime.DaysInMonth(year, this.Month) - 1 - day) / 7);
            return first.DayOfYear - 1 + day;
        }
    }
}
