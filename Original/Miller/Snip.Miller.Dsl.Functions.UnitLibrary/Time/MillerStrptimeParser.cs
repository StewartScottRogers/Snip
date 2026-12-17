namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// Parses a timestamp with Miller 6.24.0's <c>strptime</c> format letters, as measured on the pinned mlr:
/// numbers take one digit up to their width, names match without regard to case, <c>%S</c> takes a
/// fraction after two digits when the format goes on, and every field is checked against the calendar.
/// Fields the format leaves out default to 0000-01-01T00:00:00.
/// </summary>
internal sealed class MillerStrptimeParser
{
    private static readonly Dictionary<char, string> Composites = new()
    {
        ['c'] = "%a %b %d %H:%M:%S %Y",
        ['D'] = "%m/%d/%y",
        ['F'] = "%Y-%m-%d",
        ['R'] = "%H:%M",
        ['T'] = "%H:%M:%S",
        ['X'] = "%H:%M:%S",
        ['x'] = "%m/%d/%y",
    };

    private static readonly Dictionary<char, Func<MillerStrptimeParser, bool>> Letters = new()
    {
        ['Y'] = parser => parser.ReadNumber(4, value => parser.year = value),
        ['y'] = parser => parser.ReadNumber(2, value => parser.year = value < 69 ? 2000 + value : 1900 + value),
        ['m'] = parser => parser.ReadNumber(2, value => parser.SetMonth((int)value)),
        ['d'] = parser => parser.ReadNumber(2, value => parser.SetDay((int)value)),
        ['e'] = parser => parser.ReadNumber(2, value => parser.SetDay((int)value)),
        ['H'] = parser => parser.ReadNumber(2, value => parser.hour = (int)value),
        ['k'] = parser => parser.ReadNumber(2, value => parser.hour = (int)value),
        ['I'] = parser => parser.ReadTwelveHour(),
        ['l'] = parser => parser.ReadTwelveHour(),
        ['M'] = parser => parser.ReadNumber(2, value => parser.minute = (int)value),
        ['j'] = parser => parser.ReadNumber(3, value => parser.dayOfYear = (int)value),
        ['f'] = parser => parser.ReadFraction(),
        ['b'] = parser => parser.ReadName(MillerStrftimeFormatter.MonthNames, abbreviated: true, index => parser.SetMonth(index + 1)),
        ['h'] = parser => parser.ReadName(MillerStrftimeFormatter.MonthNames, abbreviated: true, index => parser.SetMonth(index + 1)),
        ['B'] = parser => parser.ReadName(MillerStrftimeFormatter.MonthNames, abbreviated: false, index => parser.SetMonth(index + 1)),
        ['a'] = parser => parser.ReadName(MillerStrftimeFormatter.DayNames, abbreviated: true, _ => { }),
        ['A'] = parser => parser.ReadName(MillerStrftimeFormatter.DayNames, abbreviated: false, _ => { }),
        ['p'] = parser => parser.ReadMeridiem(),
        ['z'] = parser => parser.ReadOffset(),
        ['Z'] = parser => parser.ReadZoneName(),
        ['%'] = parser => parser.ReadLiteral('%'),
    };

    private readonly string input;
    private int position;
    private long year;
    private int month = 1;
    private int day = 1;
    private int hour;
    private int minute;
    private int second;
    private int nanosecond;
    private int? dayOfYear;
    private bool monthOrDaySet;
    private bool twelveHour;
    private int meridiemHours = -1;
    private long offsetSeconds;
    private bool offsetGiven;
    private string? zoneName;

    private MillerStrptimeParser(string input) => this.input = input;

    /// <summary>
    /// Parses <paramref name="input"/> with <paramref name="format"/> as a wall-clock time in
    /// <paramref name="zone"/>; an offset the text gives with <c>%z</c> wins over the zone.
    /// </summary>
    /// <param name="input">The timestamp text.</param>
    /// <param name="format">The format: literal text and <c>%</c> letters.</param>
    /// <param name="zone">The zone the wall-clock time is in.</param>
    /// <returns>The instant in UTC, or <see langword="null"/> when the text does not match or names no real time.</returns>
    public static MillerUtcTime? Parse(string input, string format, MillerTimeZone zone)
    {
        MillerStrptimeParser parser = new(input);
        if (!parser.Match(format) || parser.position != input.Length)
        {
            return null;
        }

        MillerUtcTime? resolved = parser.Resolve();
        return resolved is MillerUtcTime wall && !parser.offsetGiven
            ? MillerUtcTime.FromEpochSeconds(zone.WallToEpochSeconds(wall.EpochSeconds, parser.zoneName), wall.Nanosecond)
            : resolved;
    }

    private bool Match(string format)
    {
        for (int index = 0; index < format.Length; index++)
        {
            bool matched = format[index] == '%'
                ? this.MatchDirective(format, ++index)
                : this.ReadLiteral(format[index]);
            if (!matched)
            {
                return false;
            }
        }

        return true;
    }

    private bool MatchDirective(string format, int index)
    {
        if (index >= format.Length)
        {
            return false;
        }

        char letter = format[index];
        if (letter == 'S')
        {
            return this.ReadSeconds(index + 1 < format.Length ? format[index + 1] : '\0');
        }

        if (Composites.TryGetValue(letter, out string? composite))
        {
            return this.Match(composite);
        }

        return Letters.TryGetValue(letter, out Func<MillerStrptimeParser, bool>? read) && read(this);
    }

    private MillerUtcTime? Resolve()
    {
        if (!this.TryResolveDays(out long days) || !this.TryResolveHour(out int resolvedHour) || this.minute > 59 || this.second > 59)
        {
            return null;
        }

        long seconds = (days * 86_400) + (resolvedHour * 3600L) + (this.minute * 60L) + this.second - this.offsetSeconds;
        return MillerUtcTime.FromEpochSeconds(seconds, this.nanosecond);
    }

    private bool TryResolveDays(out long days)
    {
        days = MillerUtcTime.DaysFromCivil(this.year, this.month, this.day);
        bool validDate = (uint)(this.month - 1) < 12 && (uint)(this.day - 1) < (uint)MillerUtcTime.DaysInMonth(this.year, this.month);
        return validDate && (this.dayOfYear is not int yearDay || this.TryApplyDayOfYear(yearDay, ref days));
    }

    private bool TryApplyDayOfYear(int yearDay, ref long days)
    {
        long firstOfYear = MillerUtcTime.DaysFromCivil(this.year, 1, 1);
        long daysInYear = MillerUtcTime.DaysFromCivil(this.year + 1, 1, 1) - firstOfYear;
        long fromYearDay = firstOfYear + yearDay - 1;
        bool consistent = !this.monthOrDaySet || days == fromYearDay;
        days = fromYearDay;
        return (ulong)(yearDay - 1) < (ulong)daysInYear && consistent;
    }

    private bool TryResolveHour(out int resolvedHour)
    {
        resolvedHour = this.meridiemHours < 0 ? this.hour : (this.hour % 12) + this.meridiemHours;
        return this.hour <= (this.twelveHour ? 12 : 23);
    }

    private bool ReadLiteral(char expected)
    {
        if (this.position >= this.input.Length || this.input[this.position] != expected)
        {
            return false;
        }

        this.position++;
        return true;
    }

    private int CountDigits(int start, int width)
    {
        int count = 0;
        while (count < width && start + count < this.input.Length && char.IsAsciiDigit(this.input[start + count]))
        {
            count++;
        }

        return count;
    }

    private bool ReadNumber(int width, Action<long> store)
    {
        int count = this.CountDigits(this.position, width);
        if (count == 0)
        {
            return false;
        }

        store(long.Parse(this.input.AsSpan(this.position, count), System.Globalization.CultureInfo.InvariantCulture));
        this.position += count;
        return true;
    }

    private void SetMonth(int value)
    {
        this.month = value;
        this.monthOrDaySet = true;
    }

    private void SetDay(int value)
    {
        this.day = value;
        this.monthOrDaySet = true;
    }

    private bool ReadTwelveHour()
    {
        this.twelveHour = true;
        return this.ReadNumber(2, value => this.hour = (int)value);
    }

    private bool ReadSeconds(char nextFormatCharacter)
    {
        int start = this.position;
        if (!this.ReadNumber(2, value => this.second = (int)value))
        {
            return false;
        }

        char next = this.Peek();
        bool hasFraction = (this.position - start == 2) & (next is '.' or ',') & (next != nextFormatCharacter);
        return !hasFraction || this.ReadSecondsFraction(nextFormatCharacter);
    }

    private bool ReadSecondsFraction(char terminator)
    {
        int digitsStart = this.position + 1;
        int end = this.input.IndexOf(terminator, digitsStart);
        if (end <= digitsStart || this.CountDigits(digitsStart, end - digitsStart) != end - digitsStart)
        {
            return false;
        }

        this.nanosecond = ParseNanoseconds(this.input.AsSpan(digitsStart, end - digitsStart));
        this.position = end;
        return true;
    }

    private char Peek() => this.position < this.input.Length ? this.input[this.position] : '\0';

    private bool ReadFraction()
    {
        if (this.position < this.input.Length && this.input[this.position] == '.')
        {
            this.position++;
        }

        int count = this.CountDigits(this.position, 9);
        this.nanosecond = ParseNanoseconds(this.input.AsSpan(this.position, count));
        this.position += count;
        return true;
    }

    private bool ReadName(string[] names, bool abbreviated, Action<int> store)
    {
        for (int index = 0; index < names.Length; index++)
        {
            string name = abbreviated ? names[index][..3] : names[index];
            if (this.input.AsSpan(this.position).StartsWith(name, StringComparison.OrdinalIgnoreCase))
            {
                store(index);
                this.position += name.Length;
                return true;
            }
        }

        return false;
    }

    private bool ReadMeridiem()
    {
        ReadOnlySpan<char> rest = this.input.AsSpan(this.position);
        bool morning = rest.StartsWith("AM", StringComparison.OrdinalIgnoreCase);
        if (!morning && !rest.StartsWith("PM", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        this.meridiemHours = morning ? 0 : 12;
        this.position += 2;
        return true;
    }

    private bool ReadOffset()
    {
        char sign = this.Peek();
        if (sign is not ('+' or '-') || this.CountDigits(this.position + 1, 4) != 4)
        {
            return false;
        }

        int hours = int.Parse(this.input.AsSpan(this.position + 1, 2), System.Globalization.CultureInfo.InvariantCulture);
        int minutes = int.Parse(this.input.AsSpan(this.position + 3, 2), System.Globalization.CultureInfo.InvariantCulture);
        long magnitude = (hours * 3600L) + (minutes * 60L);
        this.offsetSeconds = sign == '-' ? -magnitude : magnitude;
        this.offsetGiven = true;
        this.position += 5;
        return true;
    }

    private bool ReadZoneName()
    {
        int start = this.position;
        while (this.position < this.input.Length && char.IsAsciiLetterUpper(this.input[this.position]))
        {
            this.position++;
        }

        this.zoneName = this.input[start..this.position];
        return this.position > start;
    }

    private static int ParseNanoseconds(ReadOnlySpan<char> digits)
    {
        int nanoseconds = 0;
        for (int index = 0; index < 9; index++)
        {
            nanoseconds = (nanoseconds * 10) + (index < digits.Length ? digits[index] - '0' : 0);
        }

        return nanoseconds;
    }
}
