using System.Globalization;
using System.Text;

namespace Snip.Eza.Metadata;

/// <summary>
/// A strftime format as eza's <c>--time-style=+FORMAT</c> takes it, measured from eza 0.23.5: numeric fields
/// take the padding flags <c>-</c> (none), <c>_</c> (spaces) and <c>0</c> (zeros); <c>%.f</c>, <c>%.3f</c>,
/// <c>%.6f</c>, <c>%.9f</c>, <c>%3f</c>, <c>%6f</c>, <c>%9f</c> and <c>%:z</c> are understood. An unknown
/// specifier or a lone <c>%</c> makes eza panic; <see cref="Format"/> throws <see cref="FormatException"/> there.
/// </summary>
/// <param name="pattern">The format, without eza's leading <c>+</c>.</param>
public sealed class CustomTimeFormat(string pattern)
{
    private static readonly Dictionary<char, NumericField> NumericFields = new()
    {
        ['Y'] = new(t => t.Year, 4, '0'),
        ['C'] = new(t => t.Year / 100, 2, '0'),
        ['y'] = new(t => t.Year % 100, 2, '0'),
        ['m'] = new(t => t.Month, 2, '0'),
        ['d'] = new(t => t.Day, 2, '0'),
        ['e'] = new(t => t.Day, 2, ' '),
        ['H'] = new(t => t.Hour, 2, '0'),
        ['k'] = new(t => t.Hour, 2, ' '),
        ['I'] = new(Hour12, 2, '0'),
        ['l'] = new(Hour12, 2, ' '),
        ['M'] = new(t => t.Minute, 2, '0'),
        ['S'] = new(t => t.Second, 2, '0'),
        ['j'] = new(t => t.DayOfYear, 3, '0'),
        ['u'] = new(t => (((int)t.DayOfWeek + 6) % 7) + 1, 1, '0'),
        ['w'] = new(t => (int)t.DayOfWeek, 1, '0'),
        ['U'] = new(t => (t.DayOfYear - 1 + 7 - (int)t.DayOfWeek) / 7, 2, '0'),
        ['W'] = new(t => (t.DayOfYear - 1 + 7 - (((int)t.DayOfWeek + 6) % 7)) / 7, 2, '0'),
        ['V'] = new(t => ISOWeek.GetWeekOfYear(t.DateTime), 2, '0'),
        ['G'] = new(t => ISOWeek.GetYear(t.DateTime), 4, '0'),
        ['g'] = new(t => ISOWeek.GetYear(t.DateTime) % 100, 2, '0'),
        ['s'] = new(t => t.ToUnixTimeSeconds(), 1, '0'),
    };

    private static readonly Dictionary<string, Func<DateTimeOffset, string>> TextFields = new(StringComparer.Ordinal)
    {
        ["b"] = t => Invariant(t, "MMM"),
        ["h"] = t => Invariant(t, "MMM"),
        ["B"] = t => Invariant(t, "MMMM"),
        ["a"] = t => Invariant(t, "ddd"),
        ["A"] = t => Invariant(t, "dddd"),
        ["p"] = t => t.Hour < 12 ? "AM" : "PM",
        ["P"] = t => t.Hour < 12 ? "am" : "pm",
        ["z"] = t => Offset(t.Offset, string.Empty),
        [":z"] = t => Offset(t.Offset, ":"),
        ["Z"] = t => Offset(t.Offset, ":"),
        ["f"] = t => Nanoseconds(t).ToString("D9", CultureInfo.InvariantCulture),
        ["3f"] = t => Nanoseconds(t).ToString("D9", CultureInfo.InvariantCulture)[..3],
        ["6f"] = t => Nanoseconds(t).ToString("D9", CultureInfo.InvariantCulture)[..6],
        ["9f"] = t => Nanoseconds(t).ToString("D9", CultureInfo.InvariantCulture),
        [".f"] = ShortestFraction,
        [".3f"] = t => "." + Nanoseconds(t).ToString("D9", CultureInfo.InvariantCulture)[..3],
        [".6f"] = t => "." + Nanoseconds(t).ToString("D9", CultureInfo.InvariantCulture)[..6],
        [".9f"] = t => "." + Nanoseconds(t).ToString("D9", CultureInfo.InvariantCulture),
        ["D"] = t => new CustomTimeFormat("%m/%d/%y").Format(t),
        ["x"] = t => new CustomTimeFormat("%m/%d/%y").Format(t),
        ["F"] = t => new CustomTimeFormat("%Y-%m-%d").Format(t),
        ["T"] = t => new CustomTimeFormat("%H:%M:%S").Format(t),
        ["X"] = t => new CustomTimeFormat("%H:%M:%S").Format(t),
        ["R"] = t => new CustomTimeFormat("%H:%M").Format(t),
        ["r"] = t => new CustomTimeFormat("%I:%M:%S %p").Format(t),
        ["c"] = t => new CustomTimeFormat("%a %b %e %H:%M:%S %Y").Format(t),
        ["n"] = _ => "\n",
        ["t"] = _ => "\t",
        ["%"] = _ => "%",
    };

    /// <summary>Gets the format, without eza's leading <c>+</c>.</summary>
    public string Pattern { get; } = pattern;

    /// <summary>Writes <paramref name="local"/>, already in the local time zone, in this format.</summary>
    /// <param name="local">The timestamp.</param>
    /// <returns>The formatted text.</returns>
    /// <exception cref="FormatException">The format holds an unknown specifier or ends in a lone <c>%</c>.</exception>
    public string Format(DateTimeOffset local)
    {
        StringBuilder text = new();
        int index = 0;
        while (index < Pattern.Length)
        {
            index = Pattern[index] == '%'
                ? AppendSpecifier(text, local, index + 1)
                : AppendLiteral(text, index);
        }

        return text.ToString();
    }

    private static long Hour12(DateTimeOffset t) => t.Hour % 12 == 0 ? 12 : t.Hour % 12;

    private static string Invariant(DateTimeOffset t, string format) => t.ToString(format, CultureInfo.InvariantCulture);

    private static long Nanoseconds(DateTimeOffset t) => t.Ticks % TimeSpan.TicksPerSecond * 100;

    private static string ShortestFraction(DateTimeOffset t)
    {
        string digits = Nanoseconds(t).ToString("D9", CultureInfo.InvariantCulture);
        int length = digits.EndsWith("000000", StringComparison.Ordinal) ? 3 : digits.EndsWith("000", StringComparison.Ordinal) ? 6 : 9;
        return Nanoseconds(t) == 0 ? string.Empty : "." + digits[..length];
    }

    private static string Offset(TimeSpan offset, string separator)
    {
        string sign = offset < TimeSpan.Zero ? "-" : "+";
        TimeSpan magnitude = offset.Duration();
        return string.Create(CultureInfo.InvariantCulture, $"{sign}{magnitude.Hours:D2}{separator}{magnitude.Minutes:D2}");
    }

    private int AppendLiteral(StringBuilder text, int index)
    {
        text.Append(Pattern[index]);
        return index + 1;
    }

    private int AppendSpecifier(StringBuilder text, DateTimeOffset local, int start)
    {
        char? padding = PaddingFlagAt(start);
        int index = padding is null ? start : start + 1;
        if (index < Pattern.Length && NumericFields.TryGetValue(Pattern[index], out NumericField? field))
        {
            text.Append(field.Format(local, padding));
            return index + 1;
        }

        return AppendTextSpecifier(text, local, index);
    }

    private char? PaddingFlagAt(int index) =>
        index < Pattern.Length && Pattern[index] is '-' or '_' or '0' ? Pattern[index] : null;

    private int AppendTextSpecifier(StringBuilder text, DateTimeOffset local, int index)
    {
        foreach (int length in (int[])[3, 2, 1])
        {
            if (index + length <= Pattern.Length && TextFields.TryGetValue(Pattern.Substring(index, length), out Func<DateTimeOffset, string>? textField))
            {
                text.Append(textField(local));
                return index + length;
            }
        }

        throw new FormatException("a Display implementation returned an error unexpectedly: Error");
    }

    private sealed record NumericField(Func<DateTimeOffset, long> Value, int Width, char Padding)
    {
        public string Format(DateTimeOffset local, char? flag)
        {
            string digits = Value(local).ToString(CultureInfo.InvariantCulture);
            char padding = flag switch
            {
                '_' => ' ',
                '0' => '0',
                _ => Padding,
            };
            return flag == '-' ? digits : digits.PadLeft(Width, padding);
        }
    }
}
