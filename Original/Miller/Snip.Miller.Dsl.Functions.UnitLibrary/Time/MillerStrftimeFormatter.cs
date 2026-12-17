using System.Globalization;
using System.Text;

namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// Formats a UTC instant with Miller 6.24.0's <c>strftime</c> format letters (lestrrat-go/strftime's set
/// plus Miller's <c>%1S</c> to <c>%9S</c>, <c>%N</c>, <c>%O</c> and <c>%s</c>), as measured on the pinned mlr.
/// </summary>
internal static class MillerStrftimeFormatter
{
    /// <summary>The English day names, Sunday first.</summary>
    internal static readonly string[] DayNames = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];

    /// <summary>The English month names, January first.</summary>
    internal static readonly string[] MonthNames =
        ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];


    private static readonly Dictionary<char, Func<MillerUtcTime, string>> Letters = new()
    {
        ['A'] = time => DayNames[time.DayOfWeek],
        ['a'] = time => DayNames[time.DayOfWeek][..3],
        ['B'] = time => MonthNames[time.Month - 1],
        ['b'] = time => MonthNames[time.Month - 1][..3],
        ['h'] = time => MonthNames[time.Month - 1][..3],
        ['C'] = time => Pad(time.Year / 100, 2),
        ['d'] = time => Pad(time.Day, 2),
        ['e'] = time => SpacePad(time.Day),
        ['G'] = time => Pad(IsoWeekYear(time).Year, 4),
        ['g'] = time => Pad(Math.Abs(IsoWeekYear(time).Year) % 100, 2),
        ['H'] = time => Pad(time.Hour, 2),
        ['I'] = time => Pad(TwelveHour(time.Hour), 2),
        ['j'] = time => Pad(time.DayOfYear, 3),
        ['k'] = time => SpacePad(time.Hour),
        ['l'] = time => SpacePad(TwelveHour(time.Hour)),
        ['M'] = time => Pad(time.Minute, 2),
        ['m'] = time => Pad(time.Month, 2),
        ['N'] = time => Pad(time.Nanosecond, 9),
        ['O'] = time => Pad(time.Nanosecond, 9),
        ['n'] = _ => "\n",
        ['p'] = time => time.Hour < 12 ? "AM" : "PM",
        ['S'] = time => Pad(time.Second, 2),
        ['s'] = time => time.EpochSeconds.ToString(CultureInfo.InvariantCulture),
        ['t'] = _ => "\t",
        ['U'] = time => Pad((time.DayOfYear - 1 + 7 - time.DayOfWeek) / 7, 2),
        ['u'] = time => time.DayOfWeek == 0 ? "7" : time.DayOfWeek.ToString(CultureInfo.InvariantCulture),
        ['V'] = time => Pad(IsoWeekYear(time).Week, 2),
        ['W'] = time => Pad((time.DayOfYear - 1 + 7 - ((time.DayOfWeek + 6) % 7)) / 7, 2),
        ['w'] = time => time.DayOfWeek.ToString(CultureInfo.InvariantCulture),
        ['Y'] = time => Pad(time.Year, 4),
        ['y'] = time => Pad(Math.Abs(time.Year) % 100, 2),
        ['Z'] = _ => "UTC",
        ['z'] = _ => "+0000",
        ['%'] = _ => "%",
        ['c'] = time => Expand(time, "%a %b %e %H:%M:%S %Y"),
        ['D'] = time => Expand(time, "%m/%d/%y"),
        ['F'] = time => Expand(time, "%Y-%m-%d"),
        ['R'] = time => Expand(time, "%H:%M"),
        ['r'] = time => Expand(time, "%I:%M:%S %p"),
        ['T'] = time => Expand(time, "%H:%M:%S"),
        ['v'] = time => Expand(time, "%e-%b-%Y"),
        ['X'] = time => Expand(time, "%H:%M:%S"),
        ['x'] = time => Expand(time, "%m/%d/%y"),
    };

    /// <summary>Formats <paramref name="time"/> with <paramref name="format"/>.</summary>
    /// <param name="time">The instant.</param>
    /// <param name="format">The format: literal text and <c>%</c> letters.</param>
    /// <returns>The text, or <see langword="null"/> when the format has a letter Miller rejects or ends in <c>%</c>.</returns>
    public static string? Format(MillerUtcTime time, string format)
    {
        StringBuilder text = new();
        int index = 0;
        while (index < format.Length)
        {
            if (format[index] != '%')
            {
                text.Append(format[index]);
                index++;
                continue;
            }

            index = AppendDirective(text, time, format, index + 1);
            if (index < 0)
            {
                return null;
            }
        }

        return text.ToString();
    }

    /// <summary>Writes seconds with <paramref name="places"/> decimal places, truncated: <c>05.123</c>.</summary>
    /// <param name="time">The instant.</param>
    /// <param name="places">1 to 9.</param>
    /// <returns>The seconds text.</returns>
    internal static string FractionalSeconds(MillerUtcTime time, int places) =>
        Pad(time.Second, 2) + "." + Pad(time.Nanosecond, 9)[..places];

    /// <summary>Writes a number as Go's appendInt does: a minus sign, then the magnitude zero-padded to <paramref name="width"/>.</summary>
    /// <param name="value">The number.</param>
    /// <param name="width">The fewest digits.</param>
    /// <returns>The text.</returns>
    internal static string Pad(long value, int width)
    {
        string digits = Math.Abs(value).ToString(CultureInfo.InvariantCulture).PadLeft(width, '0');
        return value < 0 ? "-" + digits : digits;
    }

    private static int AppendDirective(StringBuilder text, MillerUtcTime time, string format, int index)
    {
        if (index >= format.Length)
        {
            return -1;
        }

        char letter = format[index];
        if ((uint)(letter - '1') < 9)
        {
            text.Append(FractionalSeconds(time, letter - '0'));
            return SkipSecondsLetter(format, index + 1);
        }

        if (!Letters.TryGetValue(letter, out Func<MillerUtcTime, string>? write))
        {
            return -1;
        }

        text.Append(write(time));
        return index + 1;
    }

    private static int SkipSecondsLetter(string format, int index) => index < format.Length && format[index] == 'S' ? index + 1 : index;

    private static string Expand(MillerUtcTime time, string composite) => Format(time, composite)!;

    private static string SpacePad(int value) => value.ToString(CultureInfo.InvariantCulture).PadLeft(2, ' ');

    private static int TwelveHour(int hour) => hour % 12 == 0 ? 12 : hour % 12;

    private static (long Year, int Week) IsoWeekYear(MillerUtcTime time)
    {
        int isoDayOfWeek = time.DayOfWeek == 0 ? 7 : time.DayOfWeek;
        long thursday = time.EpochDays - isoDayOfWeek + 4;
        (long year, _, _) = MillerUtcTime.CivilFromDays(thursday);
        long week = ((thursday - MillerUtcTime.DaysFromCivil(year, 1, 1)) / 7) + 1;
        return (year, (int)week);
    }
}
