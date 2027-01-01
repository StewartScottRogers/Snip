using System.Globalization;
using System.Text;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// Apple's <c>strftime</c> in the C locale, but for the date of <c>%x</c>, which the caller gives as its locale writes
/// it; measured on macOS (ADR-0211): one
/// padding flag <c>-</c>, <c>_</c> or <c>0</c>, one <c>E</c> or <c>O</c> that changes nothing, no width; an unknown
/// conversion writes its character without the <c>%</c>, and the only failure is a result jq's buffer (the format's
/// bytes plus 100) cannot hold.
/// </summary>
internal sealed class JqAppleStrftime
{
    private static readonly Dictionary<char, Func<JqAppleStrftime, char, string>> Conversions = new()
    {
        ['a'] = (writer, _) => JqUnixStrftimeText.Abbreviation(JqEnglishNames.Days, writer.time.WeekDay),
        ['A'] = (writer, _) => JqUnixStrftimeText.Name(JqEnglishNames.Days, writer.time.WeekDay),
        ['b'] = (writer, _) => JqUnixStrftimeText.Abbreviation(JqEnglishNames.Months, writer.time.Month),
        ['h'] = (writer, _) => JqUnixStrftimeText.Abbreviation(JqEnglishNames.Months, writer.time.Month),
        ['B'] = (writer, _) => JqUnixStrftimeText.Name(JqEnglishNames.Months, writer.time.Month),
        ['c'] = (writer, _) => writer.Expand("%a %b %e %H:%M:%S %Y"),
        ['+'] = (writer, _) => writer.Expand("%a %b %e %H:%M:%S %Z %Y"),
        ['D'] = (writer, _) => writer.Expand("%m/%d/%y"),
        ['x'] = (writer, _) => writer.Expand(writer.dateFormat),
        ['F'] = (writer, _) => writer.Expand("%Y-%m-%d"),
        ['r'] = (writer, _) => writer.Expand("%I:%M:%S %p"),
        ['R'] = (writer, _) => writer.Expand("%H:%M"),
        ['T'] = (writer, _) => writer.Expand("%H:%M:%S"),
        ['X'] = (writer, _) => writer.Expand("%H:%M:%S"),
        ['v'] = (writer, _) => writer.Expand("%e-%b-%Y"),
        ['C'] = (writer, _) => Century(writer.time.FullYear),
        ['y'] = (writer, _) => YearOfCentury(writer.time.FullYear),
        ['Y'] = (writer, _) => Century(writer.time.FullYear) + YearOfCentury(writer.time.FullYear),
        ['g'] = (writer, _) => YearOfCentury(JqAppleWeekNumbers.IsoWeek(writer.time).Year),
        ['G'] = (writer, _) => Century(JqAppleWeekNumbers.IsoWeek(writer.time).Year) + YearOfCentury(JqAppleWeekNumbers.IsoWeek(writer.time).Year),
        ['d'] = (writer, padding) => Number(writer.time.Day, 2, padding, '0'),
        ['e'] = (writer, padding) => Number(writer.time.Day, 2, padding, '_'),
        ['H'] = (writer, padding) => Number(writer.time.Hour, 2, padding, '0'),
        ['k'] = (writer, padding) => Number(writer.time.Hour, 2, padding, '_'),
        ['I'] = (writer, padding) => Number(TwelveHour(writer.time.Hour), 2, padding, '0'),
        ['l'] = (writer, padding) => Number(TwelveHour(writer.time.Hour), 2, padding, '_'),
        ['j'] = (writer, padding) => Number(writer.time.YearDay + 1, 3, padding, '0'),
        ['m'] = (writer, padding) => Number(writer.time.Month + 1, 2, padding, '0'),
        ['M'] = (writer, padding) => Number(writer.time.Minute, 2, padding, '0'),
        ['S'] = (writer, padding) => Number(writer.time.Second, 2, padding, '0'),
        ['U'] = (writer, padding) => Number(JqWeekNumbers.SundayWeek(writer.time), 2, padding, '0'),
        ['V'] = (writer, padding) => Number(JqAppleWeekNumbers.IsoWeek(writer.time).Week, 2, padding, '0'),
        ['W'] = (writer, padding) => Number(JqAppleWeekNumbers.MondayWeek(writer.time), 2, padding, '0'),
        ['u'] = (writer, _) => Number(writer.time.WeekDay == 0 ? 7 : writer.time.WeekDay, 1, '-', '-'),
        ['w'] = (writer, _) => Number(writer.time.WeekDay, 1, '-', '-'),
        ['n'] = (_, _) => "\n",
        ['t'] = (_, _) => "\t",
        ['p'] = (writer, _) => writer.time.Hour >= 12 ? "PM" : "AM",
        ['s'] = (writer, _) => writer.secondsSinceEpoch().ToString(CultureInfo.InvariantCulture),
        ['z'] = (writer, padding) => writer.UtcOffset(padding),
        ['Z'] = (writer, _) => writer.time.ZoneName,
    };

    private readonly JqBrokenDownTime time;
    private readonly TimeSpan standardOffset;
    private readonly Func<long> secondsSinceEpoch;

    private readonly string dateFormat;

    private JqAppleStrftime(JqBrokenDownTime time, TimeSpan standardOffset, Func<long> secondsSinceEpoch, string dateFormat)
    {
        this.dateFormat = dateFormat;
        this.time = time;
        this.standardOffset = standardOffset;
        this.secondsSinceEpoch = secondsSinceEpoch;
    }

    /// <summary>Formats broken-down time.</summary>
    /// <param name="time">The fields.</param>
    /// <param name="format">The format.</param>
    /// <param name="standardOffset">The zone's standard offset, which <c>%z</c> writes outside daylight saving time.</param>
    /// <param name="secondsSinceEpoch">Gets what <c>%s</c> writes.</param>
    /// <param name="dateFormat">What <c>%x</c> writes (<see cref="JqAppleCLibrary.DateFormat"/>).</param>
    /// <returns>The text, or <see langword="null"/> where jq reports "unknown system failure".</returns>
    public static string? Format(JqBrokenDownTime time, string format, TimeSpan standardOffset, Func<long> secondsSinceEpoch, string dateFormat)
    {
        ArgumentNullException.ThrowIfNull(format);
        string text = new JqAppleStrftime(time, standardOffset, secondsSinceEpoch, dateFormat).Expand(format);
        bool failed = (text.Length == 0 && format.Length > 0) || Encoding.UTF8.GetByteCount(text) >= Encoding.UTF8.GetByteCount(format) + 100;
        return failed ? null : text;
    }

    /// <summary>The year without its last two digits, so that with <see cref="YearOfCentury"/> it writes the year.</summary>
    private static string Century(long year) => year is > -100 and < 0 ? "-0" : JqUnixStrftimeText.ZeroPadded(year / 100, 2);

    private static string YearOfCentury(long year) => JqUnixStrftimeText.ZeroPadded(Math.Abs(year % 100), 2);

    private static int TwelveHour(int hour) => hour % 12 == 0 ? 12 : hour % 12;

    private static string Number(long value, int width, char padding, char defaultPadding) => (padding == '\0' ? defaultPadding : padding) switch
    {
        '-' => JqUnixStrftimeText.SpacePadded(value, 0),
        '_' => JqUnixStrftimeText.SpacePadded(value, width),
        _ => JqUnixStrftimeText.ZeroPadded(value, width),
    };

    private string Expand(string format)
    {
        StringBuilder output = new();
        int index = 0;
        while (index < format.Length)
        {
            char character = format[index++];
            output.Append(character == '%' ? Convert(format, ref index) : character.ToString());
        }

        return output.ToString();
    }

    private string Convert(string format, ref int index)
    {
        char padding = ReadFlags(format, ref index);
        if (index == format.Length)
        {
            return format[^1..];
        }

        char character = format[index++];
        return Conversions.TryGetValue(character, out Func<JqAppleStrftime, char, string>? write) ? write(this, padding) : character.ToString();
    }

    /// <summary>Reads one padding flag and one modifier in any order; a second of either is the conversion's character.</summary>
    private static char ReadFlags(string format, ref int index)
    {
        const string Paddings = "-_0";
        char padding = '\0';
        string allowed = Paddings + JqFormatText.Modifiers;
        while (JqFormatText.ReadOneOf(format, ref index, allowed) is not '\0' and char flag)
        {
            if (JqFormatText.Has(Paddings, flag))
            {
                padding = flag;
                allowed = allowed.Replace(Paddings, string.Empty, StringComparison.Ordinal);
            }
            else
            {
                allowed = allowed.Replace(JqFormatText.Modifiers, string.Empty, StringComparison.Ordinal);
            }
        }

        return padding;
    }

    private string UtcOffset(char padding)
    {
        TimeSpan offset = time.IsDaylightSaving ? time.UtcOffset : standardOffset;
        return (offset < TimeSpan.Zero ? "-" : "+") + Number(JqUnixStrftimeText.HoursAndMinutes(offset), 4, padding, '0');
    }
}
