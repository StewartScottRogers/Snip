namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// The <c>strptime</c> the pinned jq-1.8.2 Windows binary links (a NetBSD-derived one), written from its measured
/// behaviour (ADR-0152), not from its source: conversions match without skipping leading blanks, a numeric
/// conversion reads digits while the next could still be in range, names match whole or abbreviated in any case,
/// blanks in the format match any run of blanks, and once a year is known the day of the year, month and day are
/// filled in from whatever else was read, with that library's quirks (<c>%x</c> and <c>%D</c> read year/month/day;
/// a day of the year past the year's end runs on through its month table).
/// </summary>
internal sealed class JqWindowsStrptime : JqStrptimeReader
{
    private static readonly int[] MonthStarts =
    [
        0, 31, 59, 90, 120, 151, 181, 212, 243, 273, 304, 334, 365,
        0, 31, 60, 91, 121, 152, 182, 213, 244, 274, 305, 335, 366,
    ];

    private static readonly Dictionary<char, Func<JqWindowsStrptime, bool>> Conversions = new()
    {
        ['a'] = parser => parser.ReadWeekDayName(),
        ['A'] = parser => parser.ReadWeekDayName(),
        ['b'] = parser => parser.ReadMonthName(),
        ['B'] = parser => parser.ReadMonthName(),
        ['h'] = parser => parser.ReadMonthName(),
        ['c'] = parser => parser.Match("%a %b %e %H:%M:%S %Y"),
        ['C'] = parser => parser.ReadCentury(),
        ['d'] = parser => parser.ReadDay(),
        ['e'] = parser => parser.ReadDay(),
        ['D'] = parser => parser.Match("%y/%m/%d"),
        ['x'] = parser => parser.Match("%y/%m/%d"),
        ['F'] = parser => parser.Match("%Y-%m-%d"),
        ['g'] = parser => parser.TryNumber(0, 99, out _),
        ['G'] = parser => parser.SkipDigits(),
        ['H'] = parser => parser.ReadHour(0, 23),
        ['k'] = parser => parser.ReadHour(0, 23),
        ['I'] = parser => parser.ReadHour(1, 12),
        ['l'] = parser => parser.ReadHour(1, 12),
        ['j'] = parser => parser.ReadYearDay(),
        ['m'] = parser => parser.ReadMonth(),
        ['M'] = parser => parser.ReadField(0, 59, minute => parser.Time.Minute = minute),
        ['n'] = parser => parser.SkipBlanks(),
        ['t'] = parser => parser.SkipBlanks(),
        ['p'] = parser => parser.ReadMeridiem(),
        ['r'] = parser => parser.Match("%I:%M:%S %p"),
        ['R'] = parser => parser.Match("%H:%M"),
        ['s'] = parser => parser.ReadEpochSeconds(),
        ['S'] = parser => parser.ReadField(0, 61, second => parser.Time.Second = second),
        ['T'] = parser => parser.Match("%H:%M:%S"),
        ['X'] = parser => parser.Match("%H:%M:%S"),
        ['u'] = parser => parser.ReadWeekDayNumber(1, 7),
        ['w'] = parser => parser.ReadWeekDayNumber(0, 6),
        ['U'] = parser => parser.ReadWeekOfYear(0),
        ['W'] = parser => parser.ReadWeekOfYear(1),
        ['V'] = parser => parser.TryNumber(0, 53, out _),
        ['y'] = parser => parser.ReadYearOfCentury(),
        ['Y'] = parser => parser.ReadYear(),
        ['z'] = parser => parser.ReadUtcOffset(),
        ['Z'] = parser => parser.ReadZoneName(),
        ['%'] = parser => parser.MatchCharacter('%'),
    };

    private readonly JqWindowsCLibrary conversions;
    private bool hasYear;
    private bool hasMonth;
    private bool hasDay;
    private bool hasYearDay;
    private bool hasWeekDay;
    private int century = -1;
    private int yearOfCentury = -1;
    private int weekOfYear = -1;
    private int firstDayOfWeek;

    private JqWindowsStrptime(string input, JqWindowsCLibrary conversions)
        : base(input)
    {
        this.conversions = conversions;
    }

    /// <summary>Parses text against a format.</summary>
    /// <param name="input">The text.</param>
    /// <param name="format">The format.</param>
    /// <param name="conversions">The local time <c>%s</c> converts to.</param>
    /// <returns>
    /// The fields with the day of the year filled in where the library fills it (the day of the week is left to
    /// jq), and the unread text, which starts with a blank, or <see langword="null"/> when the text does not match.
    /// </returns>
    public static (JqBrokenDownTime Time, string Remainder)? Parse(string input, string format, JqWindowsCLibrary conversions)
    {
        JqWindowsStrptime parser = new(input, conversions);
        if (!parser.Match(format) || !parser.EndsAtBlankOrEnd)
        {
            return null;
        }

        parser.FillInDate();
        return (parser.Time, parser.Remainder);
    }

    /// <inheritdoc/>
    protected override bool MatchConversion(string format, ref int index)
    {
        index += JqFormatText.CharacterAt(format, index) is 'E' or 'O' ? 1 : 0;
        if (!Conversions.TryGetValue(JqFormatText.CharacterAt(format, index), out Func<JqWindowsStrptime, bool>? read))
        {
            return false;
        }

        index++;
        return read(this);
    }

    private bool TryNumber(int lowest, int highest, out int value)
    {
        value = 0;
        if (!char.IsAsciiDigit(Peek()))
        {
            return false;
        }

        int digitsLeft = highest;
        do
        {
            value = (value * 10) + ReadDigit();
            digitsLeft /= 10;
        }
        while (value * 10 <= highest && digitsLeft != 0 && char.IsAsciiDigit(Peek()));
        return value >= lowest && value <= highest;
    }

    private bool ReadField(int lowest, int highest, Action<int> store)
    {
        if (!TryNumber(lowest, highest, out int value))
        {
            return false;
        }

        store(value);
        return true;
    }

    private bool ReadYear() => ReadField(0, 9999, year =>
    {
        Time.Year = year - 1900;
        century = -1;
        yearOfCentury = -1;
        hasYear = true;
    });

    private bool ReadCentury() => ReadField(0, 99, value =>
    {
        century = value;
        CombineYear();
    });

    private bool ReadYearOfCentury() => ReadField(0, 99, value =>
    {
        yearOfCentury = value;
        CombineYear();
    });

    private void CombineYear()
    {
        int year = century >= 0
            ? (century * 100) + Math.Max(yearOfCentury, 0)
            : yearOfCentury + (yearOfCentury < 69 ? 2000 : 1900);
        Time.Year = year - 1900;
        hasYear = true;
    }

    private bool ReadMonth() => ReadField(1, 12, month =>
    {
        Time.Month = month - 1;
        hasMonth = true;
    });

    private bool ReadDay() => ReadField(1, 31, day =>
    {
        Time.Day = day;
        hasDay = true;
    });

    private bool ReadYearDay() => ReadField(1, 366, day =>
    {
        Time.YearDay = day - 1;
        hasYearDay = true;
    });

    private bool ReadHour(int lowest, int highest) => ReadField(lowest, highest, hour => Time.Hour = highest == 12 ? hour % 12 : hour);

    private bool ReadWeekDayNumber(int lowest, int highest) => ReadField(lowest, highest, day =>
    {
        Time.WeekDay = day % 7;
        hasWeekDay = true;
    });

    private bool ReadWeekOfYear(int weekStartsOn) => ReadField(0, 53, week =>
    {
        weekOfYear = week;
        firstDayOfWeek = weekStartsOn;
    });

    private bool ReadWeekDayName()
    {
        int day = ReadName(JqEnglishNames.Days);
        Time.WeekDay = day;
        hasWeekDay = day >= 0;
        return hasWeekDay;
    }

    private bool ReadMonthName()
    {
        int month = ReadName(JqEnglishNames.Months);
        Time.Month = month;
        hasMonth = month >= 0;
        return hasMonth;
    }

    private bool ReadMeridiem()
    {
        bool morning = MatchWord("AM");
        if ((!morning && !MatchWord("PM")) || Time.Hour > 11)
        {
            return false;
        }

        Time.Hour += morning ? 0 : 12;
        return true;
    }

    private bool ReadEpochSeconds()
    {
        int start = Position;
        long seconds = 0;
        while (char.IsAsciiDigit(Peek()) && seconds <= int.MaxValue)
        {
            seconds = (seconds * 10) + ReadDigit();
        }

        if (Position == start || !conversions.TryLocal(seconds > int.MaxValue ? -1 : seconds, out JqBrokenDownTime? local))
        {
            return false;
        }

        Time.CopyFieldsFrom(local);
        hasYear = hasMonth = hasDay = hasYearDay = hasWeekDay = true;
        return true;
    }

    private bool ReadUtcOffset()
    {
        char sign = Peek();
        if (char.IsAsciiLetter(sign))
        {
            return SkipToBlank();
        }

        if (sign is not ('+' or '-'))
        {
            return false;
        }

        Position++;
        return TryTwoDigits(23) && ReadOffsetMinutes();
    }

    private bool ReadOffsetMinutes()
    {
        if (MatchCharacter(':'))
        {
            return TryTwoDigits(59);
        }

        return !char.IsAsciiDigit(Peek()) || TryTwoDigits(59);
    }

    private bool TryTwoDigits(int highest)
    {
        char tens = Peek();
        char units = Peek(1);
        if (!char.IsAsciiDigit(tens) || !char.IsAsciiDigit(units))
        {
            return false;
        }

        Position += 2;
        return ((tens - '0') * 10) + (units - '0') <= highest;
    }

    private bool ReadZoneName()
    {
        if (!EndsAtBlankOrEnd && char.IsAscii(Peek()) && !char.IsAsciiLetterOrDigit(Peek()))
        {
            return false;
        }

        return SkipToBlank();
    }

    private void FillInDate()
    {
        if (!hasYear)
        {
            return;
        }

        if (!hasYearDay)
        {
            FillInYearDay();
        }

        if (hasYearDay)
        {
            FillInMonthAndDay();
        }
    }

    private void FillInYearDay()
    {
        if (hasMonth && hasDay)
        {
            Time.YearDay = MonthStart(Time.Month) + Time.Day - 1;
            hasYearDay = true;
        }
        else if (weekOfYear >= 0)
        {
            Time.WeekDay = hasWeekDay ? Time.WeekDay : firstDayOfWeek;
            int firstWeekDay = JqCalendar.DayOfWeek(JqCalendar.DaysFromCivil(Time.FullYear, 1, 1));
            Time.YearDay = ((7 - firstWeekDay + firstDayOfWeek) % 7) + ((weekOfYear - 1) * 7) + Time.WeekDay - firstDayOfWeek;
            hasYearDay = true;
        }
    }

    private void FillInMonthAndDay()
    {
        if (!hasMonth)
        {
            int month = 0;
            while (MonthStart(month) <= Time.YearDay)
            {
                month++;
            }

            Time.Month = month - 1;
        }

        if (!hasDay)
        {
            Time.Day = Time.YearDay - MonthStart(Time.Month) + 1;
        }
    }

    private int MonthStart(int month)
    {
        int index = (JqCalendar.IsLeapYear(Time.FullYear) ? 13 : 0) + month;
        if (index < 0)
        {
            return 0;
        }

        return index < MonthStarts.Length ? MonthStarts[index] : int.MaxValue;
    }
}
