using System.Globalization;
using System.Text;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// glibc's <c>strftime</c> in the C locale, written from measuring jq-1.8.2's Linux build (ADR-0211): the flags
/// <c>_</c>, <c>-</c>, <c>0</c>, <c>^</c> and <c>#</c>, a width, then one <c>E</c> or <c>O</c>; an unknown conversion, or
/// one that does not take the modifier, is copied, and the only failure is a result jq's buffer (the format's bytes
/// plus 100) cannot hold.
/// </summary>
internal sealed class JqGlibcStrftime
{
    private const string EitherModifier = "EO";

    private static readonly Dictionary<char, Conversion> Conversions = new()
    {
        ['a'] = new(string.Empty, (writer, directive) => directive.Name(JqUnixStrftimeText.Abbreviation(JqEnglishNames.Days, writer.time.WeekDay))),
        ['A'] = new(string.Empty, (writer, directive) => directive.Name(JqUnixStrftimeText.Name(JqEnglishNames.Days, writer.time.WeekDay))),
        ['b'] = new("O", (writer, directive) => directive.Name(JqUnixStrftimeText.Abbreviation(JqEnglishNames.Months, writer.time.Month))),
        ['h'] = new("O", (writer, directive) => directive.Name(JqUnixStrftimeText.Abbreviation(JqEnglishNames.Months, writer.time.Month))),
        ['B'] = new("O", (writer, directive) => directive.Name(JqUnixStrftimeText.Name(JqEnglishNames.Months, writer.time.Month))),
        ['c'] = Composite("E", "%a %b %e %H:%M:%S %Y"),
        ['D'] = Composite(string.Empty, "%m/%d/%y"),
        ['F'] = Composite(string.Empty, "%Y-%m-%d"),
        ['r'] = Composite(EitherModifier, "%I:%M:%S %p"),
        ['R'] = Composite(EitherModifier, "%H:%M"),
        ['T'] = Composite(EitherModifier, "%H:%M:%S"),
        ['x'] = Composite("E", "%m/%d/%y"),
        ['X'] = Composite("E", "%H:%M:%S"),
        ['C'] = new(EitherModifier, (writer, directive) => directive.Number(JqCalendar.FloorDivide(writer.time.WrittenYear, 100), 1)),
        ['d'] = new("O", (writer, directive) => directive.Number(writer.time.Day, 2)),
        ['e'] = new("O", (writer, directive) => directive.Number(writer.time.Day, 2, ' ')),
        ['g'] = new("O", (writer, directive) => directive.Number(JqCalendar.FloorModulo(IsoYear(writer.time), 100), 2)),
        ['G'] = new("O", (writer, directive) => directive.Number(IsoYear(writer.time), 1)),
        ['H'] = new("O", (writer, directive) => directive.Number(writer.time.Hour, 2)),
        ['I'] = new("O", (writer, directive) => directive.Number(TwelveHour(writer.time.Hour), 2)),
        ['j'] = new("O", (writer, directive) => directive.Number(writer.time.YearDay + 1, 3)),
        ['k'] = new("O", (writer, directive) => directive.Number(writer.time.Hour, 2, ' ')),
        ['l'] = new("O", (writer, directive) => directive.Number(TwelveHour(writer.time.Hour), 2, ' ')),
        ['m'] = new("O", (writer, directive) => directive.Number(writer.time.Month + 1L, 2)),
        ['M'] = new("O", (writer, directive) => directive.Number(writer.time.Minute, 2)),
        ['n'] = new(EitherModifier, (_, directive) => directive.Text("\n")),
        ['t'] = new(EitherModifier, (_, directive) => directive.Text("\t")),
        ['%'] = new(EitherModifier, (_, directive) => directive.Text("%")),
        ['p'] = new(EitherModifier, (writer, directive) => directive.Uncased(directive.SwapsCase ? Meridiem(writer.time) : Meridiem(writer.time).ToUpperInvariant())),
        ['P'] = new(EitherModifier, (writer, directive) => directive.Uncased(Meridiem(writer.time))),
        ['s'] = new(EitherModifier, (writer, directive) => directive.Text(writer.secondsSinceEpoch().ToString(CultureInfo.InvariantCulture))),
        ['S'] = new("O", (writer, directive) => directive.Number(writer.time.Second, 2)),
        ['u'] = new(EitherModifier, (writer, directive) => directive.Number(((writer.time.WeekDay + 6) % 7) + 1, 1)),
        ['U'] = new("O", (writer, directive) => directive.Number(JqWeekNumbers.SundayWeek(writer.time), 2)),
        ['V'] = new("O", (writer, directive) => directive.Number(JqWeekNumbers.IsoWeek(writer.time).Week, 2)),
        ['w'] = new("O", (writer, directive) => directive.Number(writer.time.WeekDay, 1)),
        ['W'] = new("O", (writer, directive) => directive.Number(JqWeekNumbers.MondayWeek(writer.time), 2)),
        ['y'] = new(EitherModifier, (writer, directive) => directive.Number(JqCalendar.FloorModulo(writer.time.FullYear, 100), 2)),
        ['Y'] = new("E", (writer, directive) => directive.Number(writer.time.WrittenYear, 1)),
        ['z'] = new(EitherModifier, (writer, directive) => writer.UtcOffset(directive)),
        ['Z'] = new(EitherModifier, (writer, directive) => directive.SwapsCase
            ? directive.Uncased(writer.time.ZoneName.ToLowerInvariant())
            : directive.Text(writer.time.ZoneName)),
    };

    private readonly JqBrokenDownTime time;
    private readonly Func<long> secondsSinceEpoch;
    private readonly int bufferSize;

    private JqGlibcStrftime(JqBrokenDownTime time, Func<long> secondsSinceEpoch, int bufferSize)
    {
        this.time = time;
        this.secondsSinceEpoch = secondsSinceEpoch;
        this.bufferSize = bufferSize;
    }

    /// <summary>Formats broken-down time.</summary>
    /// <param name="time">The fields, normalised.</param>
    /// <param name="format">The format.</param>
    /// <param name="secondsSinceEpoch">Gets what <c>%s</c> writes: the fields read as local time, whatever zone they are in.</param>
    /// <returns>The text, or <see langword="null"/> where jq reports "unknown system failure".</returns>
    public static string? Format(JqBrokenDownTime time, string format, Func<long> secondsSinceEpoch)
    {
        ArgumentNullException.ThrowIfNull(format);
        int bufferSize = Encoding.UTF8.GetByteCount(format) + 100;
        string text = new JqGlibcStrftime(time, secondsSinceEpoch, bufferSize).Expand(format, upperCase: false);
        bool failed = (text.Length == 0 && format.Length > 0) || Encoding.UTF8.GetByteCount(text) >= bufferSize;
        return failed ? null : text;
    }

    private static Conversion Composite(string modifiers, string format)
    {
        return new Conversion(modifiers, (writer, directive) => directive.Text(writer.Expand(format, directive.UpperCase)));
    }

    private static int IsoYear(JqBrokenDownTime time) => unchecked((int)JqWeekNumbers.IsoWeek(time).Year);

    private static int TwelveHour(int hour) => hour > 12 ? hour - 12 : hour == 0 ? 12 : hour;

    private static string Meridiem(JqBrokenDownTime time) => time.Hour > 11 ? "pm" : "am";

    private string Expand(string format, bool upperCase)
    {
        StringBuilder output = new();
        int index = 0;
        while (index < format.Length)
        {
            if (format[index] == '%')
            {
                output.Append(Convert(format, ref index, upperCase));
            }
            else
            {
                output.Append(format[index++]);
            }
        }

        return output.ToString();
    }

    private string Convert(string format, ref int index, bool upperCase)
    {
        int start = index++;
        Directive directive = ReadFlagsAndWidth(format, ref index, new Directive('\0', upperCase, SwapsCase: false, Width: 0));
        char modifier = JqFormatText.ReadOneOf(format, ref index, JqFormatText.Modifiers);
        char character = JqFormatText.CharacterAt(format, index);
        index = Math.Min(index + 1, format.Length);
        if (!Conversions.TryGetValue(character, out Conversion conversion))
        {
            return directive.Text(format[start..index]);
        }

        if (modifier == '\0' || conversion.Modifiers.Contains(modifier, StringComparison.Ordinal))
        {
            return conversion.Write(this, directive);
        }

        // Measured: "%#EB" is copied in capitals, as "%#Ea" is not.
        return JqFormatText.Has("bBh", character) ? directive.Name(format[start..index]) : directive.Text(format[start..index]);
    }

    private Directive ReadFlagsAndWidth(string format, ref int index, Directive directive)
    {
        while (JqFormatText.ReadOneOf(format, ref index, "_-0^#") is not '\0' and char flag)
        {
            directive = flag switch
            {
                '^' => directive with { UpperCase = true },
                '#' => directive with { SwapsCase = true },
                _ => directive with { Padding = flag },
            };
        }

        // A width the buffer cannot hold fails whatever its exact value.
        int width = 0;
        while (JqFormatText.ReadOneOf(format, ref index, JqFormatText.Digits) is not '\0' and char digit)
        {
            width = Math.Min((width * 10) + (digit - '0'), bufferSize);
        }

        return directive with { Width = width };
    }

    private string UtcOffset(Directive directive)
    {
        if (!time.IsZoneKnown)
        {
            return string.Empty;
        }

        return directive.Text(time.UtcOffset < TimeSpan.Zero ? "-" : "+") + directive.Number(JqUnixStrftimeText.HoursAndMinutes(time.UtcOffset), 4);
    }

    /// <summary>One conversion: the modifiers it takes and what it writes.</summary>
    private readonly record struct Conversion(string Modifiers, Func<JqGlibcStrftime, Directive, string> Write);

    /// <summary>The flags and width before a conversion.</summary>
    private readonly record struct Directive(char Padding, bool UpperCase, bool SwapsCase, int Width)
    {
        /// <summary>Writes text padded to the width, in capitals under <c>^</c>.</summary>
        public string Text(string text) => Uncased(UpperCase ? string.Concat(text.Select(character => char.IsAscii(character) ? char.ToUpperInvariant(character) : character)) : text);

        /// <summary>Writes the name of a day or month, which <c>#</c> writes in capitals.</summary>
        public string Name(string name) => (this with { UpperCase = UpperCase || SwapsCase }).Text(name);

        /// <summary>Writes text padded to the width in the case it has.</summary>
        public string Uncased(string text) => text.PadLeft(Width, Padding == '0' ? '0' : ' ');

        /// <summary>Writes a number in its own least number of digits, or the width.</summary>
        public string Number(long value, int digits, char padding = '0') => (Padding == '\0' ? padding : Padding) switch
        {
            '-' => JqUnixStrftimeText.SpacePadded(value, Width),
            '0' => JqUnixStrftimeText.ZeroPadded(value, Math.Max(digits, Width)),
            _ => JqUnixStrftimeText.SpacePadded(value, Math.Max(digits, Width)),
        };
    }
}
