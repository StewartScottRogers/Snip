namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// glibc's <c>strptime</c> in the C locale, written from measuring jq-1.8.2's Linux build (ADR-0211): blanks before a
/// number are skipped, the flags <c>-</c>, <c>_</c>, <c>0</c>, <c>^</c> and <c>#</c>, a width and any <c>E</c> or <c>O</c>
/// the conversion takes are ignored, and once a part of a date is read glibc fills in the days of the week and of the year
/// itself.
/// </summary>
internal sealed class JqGlibcStrptime : JqStrptimeReader
{
    private const int MonthsInYear = 12;

    private static readonly Dictionary<char, Func<JqGlibcStrptime, bool>> Conversions = new()
    {
        ['%'] = parser => parser.MatchCharacter('%'),
        ['a'] = parser => parser.ReadWeekDayName(),
        ['A'] = parser => parser.ReadWeekDayName(),
        ['b'] = parser => parser.ReadMonthName(),
        ['B'] = parser => parser.ReadMonthName(),
        ['h'] = parser => parser.ReadMonthName(),
        ['c'] = parser => parser.MatchDate("%a %b %e %H:%M:%S %Y"),
        ['C'] = parser => parser.ReadCentury(),
        ['d'] = parser => parser.ReadDay(),
        ['e'] = parser => parser.ReadDay(),
        ['x'] = parser => parser.MatchDate("%m/%d/%y"),
        ['D'] = parser => parser.MatchDate("%m/%d/%y"),
        ['F'] = parser => parser.MatchDate("%Y-%m-%d"),
        ['g'] = parser => parser.TryNumber(0, 99, 2, out _),
        ['G'] = parser => parser.SkipDigits(),
        ['H'] = parser => parser.ReadHour(),
        ['k'] = parser => parser.ReadHour(),
        ['I'] = parser => parser.ReadTwelveHour(),
        ['l'] = parser => parser.ReadTwelveHour(),
        ['j'] = parser => parser.ReadYearDay(),
        ['m'] = parser => parser.ReadMonth(),
        ['M'] = parser => parser.ReadField(0, 59, 2, minute => parser.Time.Minute = minute),
        ['n'] = parser => parser.SkipBlanks(),
        ['t'] = parser => parser.SkipBlanks(),
        ['p'] = parser => parser.ReadMeridiem(),
        ['r'] = parser => parser.Match("%I:%M:%S %p"),
        ['R'] = parser => parser.Match("%H:%M"),
        ['s'] = parser => parser.ReadEpochSeconds(),
        ['S'] = parser => parser.ReadField(0, 61, 2, second => parser.Time.Second = second),
        ['T'] = parser => parser.Match("%H:%M:%S"),
        ['X'] = parser => parser.Match("%H:%M:%S"),
        ['u'] = parser => parser.ReadWeekDayNumber(1, 7),
        ['w'] = parser => parser.ReadWeekDayNumber(0, 6),
        ['U'] = parser => parser.ReadWeekOfYear(0),
        ['W'] = parser => parser.ReadWeekOfYear(1),
        ['V'] = parser => parser.TryNumber(0, 53, 2, out _),
        ['y'] = parser => parser.ReadYearOfCentury(),
        ['Y'] = parser => parser.ReadYear(),
        ['z'] = parser => parser.ReadUtcOffset(),
        ['Z'] = parser => parser.SkipWord(),
    };

    private readonly JqGlibcCLibrary library;
    private bool isTwelveHour;
    private bool isAfternoon;
    private bool hasDatePart;
    private bool hasMonth;
    private bool hasDay;
    private bool hasYearDay;
    private bool hasWeekDay;
    private bool hasYearOfCentury;
    private int? century;
    private int? weekOfYear;
    private bool hasSundayWeek;
    private bool isAlternativeNumber;
    private bool hasAlternativeNumber;
    private bool hasEra;

    private JqGlibcStrptime(string input, JqGlibcCLibrary library)
        : base(input)
    {
        this.library = library;
    }

    /// <summary>Parses text against a format.</summary>
    /// <param name="input">The text.</param>
    /// <param name="format">The format.</param>
    /// <param name="library">The local time <c>%s</c> converts to.</param>
    /// <returns>
    /// The fields and the unread text, which starts with a blank, or <see langword="null"/> when the text does not match.
    /// </returns>
    public static (JqBrokenDownTime Time, string Remainder)? Parse(string input, string format, JqGlibcCLibrary library)
    {
        JqGlibcStrptime parser = new(input, library);
        if (!parser.Match(format) || !parser.EndsAtBlankOrEnd)
        {
            return null;
        }

        parser.Complete();
        return (parser.Time, parser.Remainder);
    }

    /// <inheritdoc/>
    protected override bool MatchConversion(string format, ref int index)
    {
        index = JqFormatText.SkipAny(format, index, "-_0^#");
        index = JqFormatText.SkipAny(format, index, JqFormatText.Digits);
        char modifier = JqFormatText.ReadOneOf(format, ref index, JqFormatText.Modifiers);
        char character = JqFormatText.CharacterAt(format, index++);
        return TakesModifier(character, modifier)
            && MatchModifier(character, modifier)
            && Conversions.TryGetValue(character, out Func<JqGlibcStrptime, bool>? read)
            && read(this);
    }

    /// <summary>Applies what a modifier does beside being ignored.</summary>
    private bool MatchModifier(char character, char modifier)
    {
        isAlternativeNumber = modifier == 'O' && !JqFormatText.Has("bBh", character);
        if (isAlternativeNumber)
        {
            return MatchAlternativeNumber();
        }

        return modifier != 'E' || !JqFormatText.Has("CyY", character) || MatchEra(character);
    }

    /// <summary>A second number under <c>O</c> in one format fails, unless an era came first.</summary>
    private bool MatchAlternativeNumber()
    {
        bool matches = hasEra || !hasAlternativeNumber;
        hasAlternativeNumber = true;
        return matches;
    }

    /// <summary>
    /// The first year under <c>E</c> fails after a number under <c>O</c>, and <c>%Ey</c> first reads and ignores a
    /// number of up to four digits.
    /// </summary>
    private bool MatchEra(char character)
    {
        if (hasEra)
        {
            return true;
        }

        hasEra = true;
        return !hasAlternativeNumber && (character != 'y' || TryNumber(0, 9999, 4, out _));
    }

    private static bool TakesModifier(char character, char modifier) => modifier switch
    {
        'E' => JqFormatText.Has("cCyYxX", character),
        'O' => JqFormatText.Has("bBhdeHImMSUVWwy", character),
        _ => true,
    };

    private bool TryNumber(int lowest, int highest, int digits, out int value)
    {
        SkipBlanks();
        value = 0;
        if (!char.IsAsciiDigit(Peek()))
        {
            return false;
        }

        do
        {
            value = (value * 10) + ReadDigit();
            digits--;
        }
        while (digits > 0 && value * 10 <= highest && char.IsAsciiDigit(Peek()));
        return value >= lowest && value <= highest;
    }

    private bool ReadField(int lowest, int highest, int digits, Action<int> store)
    {
        if (!TryNumber(lowest, highest, digits, out int value))
        {
            return false;
        }

        store(value);
        return true;
    }

    private bool MatchDate(string format)
    {
        hasDatePart = true;
        return Match(format);
    }

    private bool ReadYear() => ReadField(0, 9999, 4, year =>
    {
        Time.Year = year - 1900;
        hasYearOfCentury = false;
        hasDatePart = true;
    });

    /// <summary>Reads the last two digits of the year; <c>%Oy</c>'s are lost to a century read with <c>%C</c>.</summary>
    private bool ReadYearOfCentury() => ReadField(0, 99, 2, year =>
    {
        Time.Year = year >= 69 ? year : year + 100;
        hasYearOfCentury |= !isAlternativeNumber;
        hasDatePart = true;
    });

    private bool ReadCentury() => ReadField(0, 99, 2, value =>
    {
        century = value;
        hasDatePart = true;
    });

    private bool ReadMonth() => ReadField(1, 12, 2, month =>
    {
        Time.Month = month - 1;
        hasMonth = hasDatePart = true;
    });

    private bool ReadDay() => ReadField(1, 31, 2, day =>
    {
        Time.Day = day;
        hasDay = hasDatePart = true;
    });

    private bool ReadYearDay() => ReadField(1, 366, 3, day =>
    {
        Time.YearDay = day - 1;
        hasYearDay = true;
    });

    private bool ReadHour() => ReadField(0, 23, 2, hour =>
    {
        Time.Hour = hour;
        isTwelveHour = false;
    });

    private bool ReadTwelveHour() => ReadField(1, 12, 2, hour =>
    {
        Time.Hour = hour % 12;
        isTwelveHour = true;
    });

    private bool ReadWeekDayNumber(int lowest, int highest) => ReadField(lowest, highest, 1, day =>
    {
        Time.WeekDay = day % 7;
        hasWeekDay = true;
    });

    private bool ReadWeekOfYear(int weekStartsOn) => ReadField(0, 53, 2, week =>
    {
        weekOfYear = week;
        hasSundayWeek |= weekStartsOn == 0;
    });

    /// <summary>
    /// Reads the name of a day. After an abbreviation glibc goes on to the later days, so <c>SunMon</c> is one Monday;
    /// after a year under <c>E</c> it leaves the last abbreviation unread.
    /// </summary>
    private bool ReadWeekDayName()
    {
        hasWeekDay = true;
        bool matched = false;
        int unread = 0;
        for (int day = 0; day < JqEnglishNames.Days.Length; day++)
        {
            string name = JqEnglishNames.Days[day];
            if (MatchWord(name))
            {
                Time.WeekDay = day;
                return true;
            }

            if (MatchWord(name[..JqEnglishNames.AbbreviationLength]))
            {
                Time.WeekDay = day;
                matched = true;
                unread = hasEra ? JqEnglishNames.AbbreviationLength : 0;
            }
        }

        Position -= unread;
        return matched;
    }

    private bool ReadMonthName()
    {
        Time.Month = ReadName(JqEnglishNames.Months);
        hasMonth = hasDatePart = true;
        return Time.Month >= 0;
    }

    private bool ReadMeridiem()
    {
        isAfternoon = !MatchWord("AM");
        return !isAfternoon || MatchWord("PM");
    }

    private bool ReadEpochSeconds()
    {
        if (!char.IsAsciiDigit(Peek()))
        {
            return false;
        }

        long seconds = 0;
        while (char.IsAsciiDigit(Peek()))
        {
            seconds = unchecked((seconds * 10) + ReadDigit());
        }

        if (!library.TryLocal(seconds, out JqBrokenDownTime? local))
        {
            return false;
        }

        Time.CopyFieldsFrom(local);
        return true;
    }

    /// <summary>Reads <c>Z</c>, or a sign, two digits of hours and maybe two of minutes, with or without a colon.</summary>
    private bool ReadUtcOffset()
    {
        SkipBlanks();
        if (MatchCharacter('Z'))
        {
            return true;
        }

        return JqFormatText.Has("+-", Peek()) && ReadOffsetDigits();
    }

    private bool ReadOffsetDigits()
    {
        Position++;
        int digits = 0;
        int value = 0;
        while (digits < 4 && char.IsAsciiDigit(Peek()))
        {
            value = (value * 10) + ReadDigit();
            digits++;
            if (digits == 2 && char.IsAsciiDigit(Peek(1)))
            {
                MatchCharacter(':');
            }
        }

        return IsOffset(digits, value);
    }

    private static bool IsOffset(int digits, int value) => digits == 2 || (digits == 4 && value % 100 < 60);

    private bool SkipWord()
    {
        SkipBlanks();
        return SkipToBlank();
    }

    /// <summary>Works out the hour, the year and whichever of the days no conversion read.</summary>
    private void Complete()
    {
        CompleteHourAndYear();
        if (hasDatePart)
        {
            CompleteDate();
        }

        if (hasWeekDay && weekOfYear is { } week)
        {
            CompleteFromWeek(week);
        }
    }

    private void CompleteHourAndYear()
    {
        Time.Hour += isTwelveHour && isAfternoon ? 12 : 0;
        if (century is { } hundreds)
        {
            Time.Year = ((hundreds - 19) * 100) + (hasYearOfCentury ? Time.Year % 100 : 0);
        }
    }

    private void CompleteDate()
    {
        if (!hasWeekDay)
        {
            if (hasYearDay)
            {
                FillInMonthAndDay();
            }

            Time.WeekDay = WeekDayOf(Time.Month, Time.Day);
        }

        if (!hasYearDay)
        {
            Time.YearDay = MonthStart(Time.Month) + Time.Day - 1;
        }
    }

    private void CompleteFromWeek(int week)
    {
        // With both %U and %W read, the week is the last one's and the first day of the week %U's.
        int firstDayOfWeek = hasSundayWeek ? 0 : 1;
        int firstWeekDay = WeekDayOf(month: 0, day: 1);
        if (!hasYearDay)
        {
            Time.YearDay = ((7 - (firstWeekDay - firstDayOfWeek)) % 7) + ((week - 1) * 7) + ((Time.WeekDay - firstDayOfWeek + 7) % 7);
        }

        FillInMonthAndDay();
    }

    private void FillInMonthAndDay()
    {
        int month = 0;
        while (month < MonthsInYear && MonthStart(month) <= Time.YearDay)
        {
            month++;
        }

        if (!hasMonth)
        {
            Time.Month = month - 1;
        }

        if (!hasDay)
        {
            Time.Day = Time.YearDay - MonthStart(month - 1) + 1;
        }
    }

    /// <summary>A date's day of the week, a day late in January and February of the year 0, where glibc's division truncates.</summary>
    private int WeekDayOf(int month, int day)
    {
        int weekDay = JqCalendar.DayOfWeek(JqCalendar.DaysFromCivil(Time.FullYear, month + 1, day));
        return Time.FullYear == 0 && month < 2 ? (weekDay + 1) % 7 : weekDay;
    }

    /// <summary>
    /// The day of the year a month starts on. The month before January, which a week 0
    /// can lead to, reads what the measured binary holds before its table: 255, or a leap year's 365 (ADR-0211).
    /// </summary>
    private int MonthStart(int month) => month switch
    {
        < 0 => JqCalendar.IsLeapYear(Time.FullYear) ? 365 : 255,
        _ => JqCalendar.DayOfYear(Time.FullYear, month + 1, 1),
    };
}
