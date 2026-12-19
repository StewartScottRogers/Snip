using System.Globalization;
using System.Text;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// The C library's <c>strftime</c> as the Windows C runtime the pinned jq-1.8.2 binary runs on answers it, measured
/// (ADR-0152): the en-US forms for <c>%c</c>, <c>%x</c>, <c>%X</c> and <c>%r</c>, the <c>#</c> flag (no leading
/// zeros; the long date for <c>%x</c> and <c>%c</c>), <c>E</c> and <c>O</c> modifiers ignored, <c>%z</c> and
/// <c>%Z</c> from the local time zone whatever the fields say, and a failure for an unknown conversion, a field a
/// conversion reads out of its range, or a result jq's buffer (the format's bytes plus 100) cannot hold.
/// </summary>
internal static class JqStrftime
{
    private static readonly string[] DayNames = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];

    private static readonly string[] MonthNames =
    [
        "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December",
    ];

    private static readonly Dictionary<char, Func<Conversion, string?>> Conversions = new()
    {
        ['a'] = conversion => conversion.ValidWeekDay ? DayNames[conversion.Time.WeekDay][..3] : null,
        ['A'] = conversion => conversion.ValidWeekDay ? DayNames[conversion.Time.WeekDay] : null,
        ['b'] = AbbreviatedMonth,
        ['h'] = AbbreviatedMonth,
        ['B'] = conversion => conversion.ValidMonth ? MonthNames[conversion.Time.Month] : null,
        ['c'] = DateAndTime,
        ['C'] = conversion => conversion.ValidYear ? conversion.Number(conversion.Time.FullYear / 100, 2) : null,
        ['d'] = conversion => conversion.ValidDay ? conversion.Number(conversion.Time.Day, 2) : null,
        ['D'] = conversion => conversion.Expand("%m/%d/%y"),
        ['e'] = DaySpacePadded,
        ['F'] = conversion => conversion.Expand("%Y-%m-%d"),
        ['g'] = conversion => conversion.ValidYear ? conversion.Number(IsoWeek(conversion.Time).Year % 100, 2) : null,
        ['G'] = conversion => conversion.ValidYear ? conversion.Number(IsoWeek(conversion.Time).Year, 4) : null,
        ['H'] = conversion => conversion.ValidHour ? conversion.Number(conversion.Time.Hour, 2) : null,
        ['I'] = conversion => conversion.ValidHour ? conversion.Number(TwelveHour(conversion.Time.Hour), 2) : null,
        ['j'] = conversion => conversion.ValidYearDay ? conversion.Number(conversion.Time.YearDay + 1, 3) : null,
        ['m'] = conversion => conversion.ValidMonth ? conversion.Number(conversion.Time.Month + 1, 2) : null,
        ['M'] = conversion => conversion.ValidMinute ? conversion.Number(conversion.Time.Minute, 2) : null,
        ['n'] = _ => "\n",
        ['p'] = conversion => conversion.ValidHour ? Meridiem(conversion.Time.Hour) : null,
        ['r'] = TimeOfDay,
        ['R'] = conversion => conversion.Expand("%H:%M"),
        ['S'] = conversion => conversion.ValidSecond ? conversion.Number(conversion.Time.Second, 2) : null,
        ['t'] = _ => "\t",
        ['T'] = conversion => conversion.Expand("%H:%M:%S"),
        ['u'] = conversion => conversion.ValidWeekDay ? IsoWeekDay(conversion.Time.WeekDay) : null,
        ['U'] = conversion => conversion.ValidWeekAndYearDay ? conversion.Number(SundayWeek(conversion.Time), 2) : null,
        ['V'] = conversion => conversion.Number(IsoWeek(conversion.Time).Week, 2),
        ['w'] = conversion => conversion.ValidWeekDay ? conversion.Number(conversion.Time.WeekDay, 1) : null,
        ['W'] = conversion => conversion.ValidWeekAndYearDay ? conversion.Number(MondayWeek(conversion.Time), 2) : null,
        ['x'] = Date,
        ['X'] = TimeOfDay,
        ['y'] = conversion => conversion.ValidYear ? conversion.Number(conversion.Time.FullYear % 100, 2) : null,
        ['Y'] = conversion => conversion.ValidYear ? conversion.Number(conversion.Time.FullYear, 4) : null,
        ['z'] = conversion => UtcOffset(conversion),
        ['Z'] = conversion => conversion.Time.IsDaylightSaving ? conversion.Zone.DaylightName : conversion.Zone.StandardName,
        ['%'] = _ => "%",
    };

    /// <summary>Formats broken-down time.</summary>
    /// <param name="time">The fields, as they are: <c>strftime</c> normalises nothing.</param>
    /// <param name="format">The format.</param>
    /// <param name="zone">The local time zone, which <c>%z</c> and <c>%Z</c> name.</param>
    /// <returns>The text, or <see langword="null"/> where the runtime fails (jq's "unknown system failure").</returns>
    public static string? Format(JqBrokenDownTime time, string format, TimeZoneInfo zone)
    {
        string? text = Expand(format, time, alternate: false, zone, allowFlags: true);
        if (text is null || (text.Length == 0 && format.Length > 0))
        {
            return null;
        }

        return Encoding.UTF8.GetByteCount(text) < Encoding.UTF8.GetByteCount(format) + 100 ? text : null;
    }

    private static string? Expand(string format, JqBrokenDownTime time, bool alternate, TimeZoneInfo zone, bool allowFlags)
    {
        StringBuilder output = new();
        int index = 0;
        while (index < format.Length)
        {
            char character = format[index++];
            if (character != '%')
            {
                output.Append(character);
                continue;
            }

            string? converted = Convert(format, ref index, new Conversion(time, alternate, zone), allowFlags);
            if (converted is null)
            {
                return null;
            }

            output.Append(converted);
        }

        return output.ToString();
    }

    private static string? Convert(string format, ref int index, Conversion conversion, bool allowFlags)
    {
        if (allowFlags)
        {
            conversion = ReadFlags(format, ref index, conversion);
        }

        if (!Conversions.TryGetValue(CharacterAt(format, index), out Func<Conversion, string?>? write))
        {
            return null;
        }

        index++;
        return write(conversion);
    }

    private static Conversion ReadFlags(string format, ref int index, Conversion conversion)
    {
        bool alternate = CharacterAt(format, index) == '#';
        index += alternate ? 1 : 0;
        index += CharacterAt(format, index) is 'E' or 'O' ? 1 : 0;
        return conversion with { Alternate = alternate };
    }

    private static char CharacterAt(string text, int index) => index < text.Length ? text[index] : '\0';

    private static string? AbbreviatedMonth(Conversion conversion) => conversion.ValidMonth ? MonthNames[conversion.Time.Month][..3] : null;

    private static string? DaySpacePadded(Conversion conversion)
    {
        if (!conversion.ValidDay)
        {
            return null;
        }

        string day = conversion.Time.Day.ToString(CultureInfo.InvariantCulture);
        return conversion.Alternate ? day : day.PadLeft(2, ' ');
    }

    private static string? Date(Conversion conversion)
    {
        if (!conversion.ValidYear || !conversion.ValidMonth || !conversion.ValidDay)
        {
            return null;
        }

        JqBrokenDownTime time = conversion.Time;
        string year = time.FullYear.ToString("0000", CultureInfo.InvariantCulture);
        if (!conversion.Alternate)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{time.Month + 1}/{time.Day}/{year}");
        }

        return conversion.ValidWeekDay
            ? string.Create(CultureInfo.InvariantCulture, $"{DayNames[time.WeekDay]}, {MonthNames[time.Month]} {time.Day}, {year}")
            : null;
    }

    private static string? TimeOfDay(Conversion conversion)
    {
        if (!conversion.ValidHour || !conversion.ValidMinute || !conversion.ValidSecond)
        {
            return null;
        }

        JqBrokenDownTime time = conversion.Time;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{TwelveHour(time.Hour)}:{time.Minute:00}:{time.Second:00} {Meridiem(time.Hour)}");
    }

    private static string? DateAndTime(Conversion conversion)
    {
        string? date = Date(conversion);
        string? timeOfDay = TimeOfDay(conversion);
        return date is null || timeOfDay is null ? null : date + " " + timeOfDay;
    }

    private static string UtcOffset(Conversion conversion)
    {
        TimeSpan offset = conversion.Time.IsDaylightSaving ? conversion.Time.DaylightUtcOffset : conversion.Zone.BaseUtcOffset;
        int minutes = (int)Math.Abs(offset.TotalMinutes);
        string sign = offset < TimeSpan.Zero ? "-" : "+";
        return string.Create(CultureInfo.InvariantCulture, $"{sign}{minutes / 60:00}{minutes % 60:00}");
    }

    private static int TwelveHour(int hour) => hour % 12 == 0 ? 12 : hour % 12;

    private static string Meridiem(int hour) => hour < 12 ? "AM" : "PM";

    private static string IsoWeekDay(int weekDay) => weekDay == 0 ? "7" : weekDay.ToString(CultureInfo.InvariantCulture);

    private static long SundayWeek(JqBrokenDownTime time) => (time.YearDay + 7 - time.WeekDay) / 7;

    private static long MondayWeek(JqBrokenDownTime time) => (time.YearDay + 7 - ((time.WeekDay + 6) % 7)) / 7;

    private static (long Year, long Week) IsoWeek(JqBrokenDownTime time)
    {
        long year = time.FullYear;
        long days = IsoWeekDays(time.YearDay, time.WeekDay);
        if (days < 0)
        {
            year--;
            days = IsoWeekDays(time.YearDay + JqCalendar.DaysInYear(year), time.WeekDay);
        }
        else
        {
            long nextYearDays = IsoWeekDays(time.YearDay - JqCalendar.DaysInYear(year), time.WeekDay);
            if (nextYearDays >= 0)
            {
                year++;
                days = nextYearDays;
            }
        }

        return (year, (days / 7) + 1);
    }

    private static long IsoWeekDays(long yearDay, int weekDay)
    {
        const int Thursday = 4;
        const int Monday = 1;
        const int BigEnoughMultipleOfSeven = 378;
        return yearDay - ((yearDay - weekDay + Thursday + BigEnoughMultipleOfSeven) % 7) + Thursday - Monday;
    }

    private readonly record struct Conversion(JqBrokenDownTime Time, bool Alternate, TimeZoneInfo Zone)
    {
        public bool ValidYear => InRange(Time.Year, -1900, 8099);

        public bool ValidMonth => InRange(Time.Month, 0, 11);

        public bool ValidDay => InRange(Time.Day, 1, 31);

        public bool ValidHour => InRange(Time.Hour, 0, 23);

        public bool ValidMinute => InRange(Time.Minute, 0, 59);

        public bool ValidSecond => InRange(Time.Second, 0, 60);

        public bool ValidWeekDay => InRange(Time.WeekDay, 0, 6);

        public bool ValidWeekAndYearDay => ValidWeekDay && ValidYearDay;

        public bool ValidYearDay => InRange(Time.YearDay, 0, 365);

        public string Number(long value, int width)
        {
            string digits = value.ToString(CultureInfo.InvariantCulture);
            return Alternate ? digits : digits.PadLeft(width, '0');
        }

        public string? Expand(string pattern) => JqStrftime.Expand(pattern, Time, Alternate, Zone, allowFlags: false);

        private static bool InRange(int value, int lowest, int highest) => (uint)(value - lowest) <= (uint)(highest - lowest);
    }
}
