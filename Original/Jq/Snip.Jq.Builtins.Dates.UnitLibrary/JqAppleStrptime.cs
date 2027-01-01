namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// Apple's <c>strptime</c> in the C locale, but for the date of <c>%x</c>, which the library gives as its locale writes
/// it; measured on macOS (ADR-0211):
/// numbers take an optional width and no blanks before them but the day's, an empty or blank year, minute or second
/// is skipped, <c>%Z</c> reads only GMT or the local zone's own names, and a time read with <c>%z</c>, <c>%s</c> or
/// <c>%Z</c> as GMT is converted to local time.
/// </summary>
internal sealed class JqAppleStrptime : JqStrptimeReader
{
    private static readonly Dictionary<char, Func<JqAppleStrptime, int, bool>> Conversions = new()
    {
        ['%'] = (parser, _) => parser.MatchCharacter('%'),
        ['+'] = (parser, _) => parser.MatchDate("%a %b %e %H:%M:%S %Z %Y"),
        ['a'] = (parser, _) => parser.ReadWeekDayName(),
        ['A'] = (parser, _) => parser.ReadWeekDayName(),
        ['b'] = (parser, _) => parser.ReadMonthName(),
        ['B'] = (parser, _) => parser.ReadMonthName(),
        ['h'] = (parser, _) => parser.ReadMonthName(),
        ['c'] = (parser, _) => parser.MatchDate("%a %b %e %H:%M:%S %Y"),
        ['C'] = (parser, width) => parser.ReadCentury(width),
        ['d'] = (parser, width) => parser.ReadDay(width),
        ['e'] = (parser, width) => parser.ReadBlankAndDay(width),
        ['D'] = (parser, _) => parser.MatchDate("%m/%d/%y"),
        ['x'] = (parser, _) => parser.MatchDate(parser.library.DateFormat),
        ['F'] = (parser, _) => parser.MatchDate("%Y-%m-%d"),
        ['H'] = (parser, width) => parser.ReadField(0, 23, width, 2, hour => parser.Time.Hour = hour),
        ['k'] = (parser, width) => parser.ReadField(0, 23, width, 2, hour => parser.Time.Hour = hour),
        ['I'] = (parser, width) => parser.ReadField(0, 12, width, 2, hour => parser.Time.Hour = hour),
        ['l'] = (parser, width) => parser.ReadField(0, 12, width, 2, hour => parser.Time.Hour = hour),
        ['j'] = (parser, width) => parser.ReadYearDay(width),
        ['m'] = (parser, width) => parser.ReadMonth(width),
        ['M'] = (parser, width) => parser.EndsAtBlankOrEnd || parser.ReadField(0, 59, width, 2, minute => parser.Time.Minute = minute),
        ['S'] = (parser, width) => parser.EndsAtBlankOrEnd || parser.ReadField(0, 60, width, 2, second => parser.Time.Second = second),
        ['n'] = (parser, _) => IsBlank(parser.Peek()) && parser.SkipBlanks(),
        ['t'] = (parser, _) => IsBlank(parser.Peek()) && parser.SkipBlanks(),
        ['p'] = (parser, _) => parser.ReadMeridiem(),
        ['r'] = (parser, _) => parser.Match("%I:%M:%S %p"),
        ['R'] = (parser, _) => parser.Match("%H:%M"),
        ['T'] = (parser, _) => parser.Match("%H:%M:%S"),
        ['X'] = (parser, _) => parser.Match("%H:%M:%S"),
        ['s'] = (parser, _) => parser.ReadEpochSeconds(),
        ['u'] = (parser, _) => parser.ReadWeekDayNumber(1, 7),
        ['w'] = (parser, _) => parser.ReadWeekDayNumber(0, 6),
        ['U'] = (parser, width) => parser.ReadWeekOfYear(0, width, firstDayOfWeek: 0, isIso: false),
        ['W'] = (parser, width) => parser.ReadWeekOfYear(0, width, firstDayOfWeek: 1, isIso: false),
        ['V'] = (parser, width) => parser.ReadWeekOfYear(1, width, firstDayOfWeek: 1, isIso: true),
        ['y'] = (parser, width) => parser.EndsAtBlankOrEnd || parser.ReadYearOfCentury(width),
        ['Y'] = (parser, width) => parser.EndsAtBlankOrEnd || parser.ReadYear(width),
        ['z'] = (parser, _) => parser.ReadUtcOffset(),
        ['Z'] = (parser, _) => parser.ReadZoneName(),
    };

    private readonly JqAppleCLibrary library;
    private bool hasYear;
    private bool hasMonth;
    private bool hasDay;
    private bool hasYearDay;
    private bool hasWeekDay;
    private bool hasCenturyOnly;
    private bool hasYearOfCenturyOnly;
    private (int Number, int FirstDayOfWeek, bool IsIso)? week;
    private long? utcOffsetSeconds;

    private bool HasDate => hasYearDay || (hasMonth && hasDay);

    private JqAppleStrptime(string input, JqAppleCLibrary library)
        : base(input)
    {
        this.library = library;
    }

    /// <summary>Parses text against a format.</summary>
    /// <param name="input">The text.</param>
    /// <param name="format">The format.</param>
    /// <param name="library">The local time a time with an offset converts to.</param>
    /// <returns>
    /// The fields, whose days of the week and year jq recomputes, and the unread text, which starts with a blank, or
    /// <see langword="null"/> when the text does not match.
    /// </returns>
    public static (JqBrokenDownTime Time, string Remainder)? Parse(string input, string format, JqAppleCLibrary library)
    {
        JqAppleStrptime parser = new(input, library);
        if (!parser.Match(format) || !parser.TryCompleteDate() || !parser.EndsAtBlankOrEnd)
        {
            return null;
        }

        JqBrokenDownTime time = parser.utcOffsetSeconds is { } offset ? library.ToLocal(parser.Time, offset) : parser.Time;
        return (time, parser.Remainder);
    }

    /// <inheritdoc/>
    protected override bool MatchConversion(string format, ref int index)
    {
        char modifier = '\0';
        while (true)
        {
            int width = ReadWidth(format, ref index);
            char character = JqFormatText.CharacterAt(format, index++);
            if (character is not ('E' or 'O'))
            {
                return Convert(character, width, modifier);
            }

            if (modifier != '\0')
            {
                return true;
            }

            modifier = character;
        }
    }

    /// <summary>Reads one conversion. <c>%Ob</c> and <c>%Oh</c>, unlike <c>%OB</c>, match nothing.</summary>
    private bool Convert(char character, int width, char modifier)
    {
        bool isShortMonthName = character is 'b' or 'h';
        return !(isShortMonthName && modifier == 'O')
            && Conversions.TryGetValue(character, out Func<JqAppleStrptime, int, bool>? read)
            && read(this, width);
    }

    /// <summary>
    /// Reads one ignored <c>0</c>, or a <c>+</c> before anything but <c>%</c>, a blank or the end (alone it is a
    /// conversion), and then a width.
    /// </summary>
    private static int ReadWidth(string format, ref int index)
    {
        index += JqFormatText.CharacterAt(format, index) == '0' || IsIgnoredPlus(format, index) ? 1 : 0;
        int width = 0;
        while (char.IsAsciiDigit(JqFormatText.CharacterAt(format, index)))
        {
            width = unchecked((width * 10) + (format[index++] - '0'));
        }

        return width;
    }

    private static bool IsIgnoredPlus(string format, int index)
    {
        return JqFormatText.CharacterAt(format, index) == '+' && !JqFormatText.Has("\0% \t\n\v\f\r", JqFormatText.CharacterAt(format, index + 1));
    }

    private bool ReadField(int lowest, int highest, int width, int defaultWidth, Action<int> store)
    {
        if (!char.IsAsciiDigit(Peek()))
        {
            return false;
        }

        int value = ReadDigits(width == 0 ? defaultWidth : width);
        store(value);
        return value >= lowest && value <= highest;
    }

    private int ReadDigits(int width)
    {
        int value = 0;
        while (width != 0 && char.IsAsciiDigit(Peek()))
        {
            value = unchecked((value * 10) + ReadDigit());
            width--;
        }

        return value;
    }

    /// <summary>Reads a year or century: digits with an optional sign, which counts in the width.</summary>
    private bool ReadSigned(int width, Action<int> store)
    {
        bool isNegative = Peek() == '-';
        if (isNegative || Peek() == '+')
        {
            Position++;
            width--;
        }
        else if (!char.IsAsciiDigit(Peek()))
        {
            return false;
        }

        int value = ReadDigits(width);
        store(isNegative ? -value : value);
        return true;
    }

    private bool MatchDate(string format)
    {
        bool matched = Match(format);
        hasYear = hasMonth = hasDay = true;
        hasCenturyOnly = hasYearOfCenturyOnly = false;
        return matched;
    }

    private bool ReadYear(int width) => ReadSigned(width == 0 ? 4 : width, year =>
    {
        Time.Year = year - 1900;
        hasYear = true;
        hasCenturyOnly = hasYearOfCenturyOnly = false;
    });

    private bool ReadYearOfCentury(int width) => ReadSigned(width == 0 ? 2 : width, year =>
    {
        if (hasCenturyOnly)
        {
            Time.Year += year % 100;
            hasCenturyOnly = false;
        }
        else
        {
            Time.Year = year < 69 ? year + 100 : year;
            hasYearOfCenturyOnly = true;
        }

        hasYear = true;
    });

    private bool ReadCentury(int width) => ReadSigned(width == 0 ? 2 : width, century =>
    {
        Time.Year = (century * 100) + (hasYearOfCenturyOnly ? Time.Year % 100 : 0) - 1900;
        hasCenturyOnly = !hasYearOfCenturyOnly;
        hasYearOfCenturyOnly = false;
        hasYear = true;
    });

    private bool ReadMonth(int width) => ReadField(1, 12, width, 2, month =>
    {
        Time.Month = month - 1;
        hasMonth = true;
    });

    private bool ReadBlankAndDay(int width)
    {
        Position += IsBlank(Peek()) ? 1 : 0;
        return ReadDay(width);
    }

    /// <summary>Reads the day of the month, before which a blank may stand in for the first of its two digits.</summary>
    private bool ReadDay(int width)
    {
        if (IsBlank(Peek()) && char.IsAsciiDigit(Peek(1)) && !char.IsAsciiDigit(Peek(2)))
        {
            Position++;
            width = 1;
        }

        return ReadField(0, 31, width, 2, day =>
        {
            Time.Day = day;
            hasDay = true;
        });
    }

    private bool ReadYearDay(int width) => ReadField(1, 366, width, 3, day =>
    {
        Time.YearDay = day - 1;
        hasYearDay = true;
    });

    private bool ReadWeekOfYear(int lowest, int width, int firstDayOfWeek, bool isIso)
    {
        return ReadField(lowest, 53, width, 2, number => week = (number, firstDayOfWeek, isIso));
    }

    private bool ReadWeekDayNumber(int lowest, int highest) => ReadField(lowest, highest, 1, 1, day =>
    {
        Time.WeekDay = day % 7;
        hasWeekDay = true;
    });

    private bool ReadWeekDayName()
    {
        Time.WeekDay = ReadName(JqEnglishNames.Days);
        hasWeekDay = true;
        return Time.WeekDay >= 0;
    }

    private bool ReadMonthName()
    {
        Time.Month = ReadName(JqEnglishNames.Months);
        hasMonth = true;
        return Time.Month >= 0;
    }

    /// <summary>Reads AM or PM, which moves an hour already read, so it must come after the hour.</summary>
    private bool ReadMeridiem()
    {
        bool isMorning = MatchWord("AM");
        if (Time.Hour > 12 || (!isMorning && !MatchWord("PM")))
        {
            return false;
        }

        Time.Hour = (Time.Hour % 12) + (isMorning ? 0 : 12);
        return true;
    }

    /// <summary>Reads seconds as C's <c>strtol</c> does, blanks and a sign before them and no digits at all being 0.</summary>
    private bool ReadEpochSeconds()
    {
        int start = Position;
        SkipBlanks();
        bool isNegative = MatchCharacter('-');
        _ = isNegative || MatchCharacter('+');
        Int128 seconds = 0;
        bool hasDigits = char.IsAsciiDigit(Peek());
        while (char.IsAsciiDigit(Peek()))
        {
            seconds = Int128.Min((seconds * 10) + ReadDigit(), long.MaxValue);
        }

        Position = hasDigits ? Position : start;
        if (library.ToUniversal((long)(isNegative ? -seconds : seconds)) is not { } time)
        {
            return false;
        }

        Time.CopyFieldsFrom(time);
        utcOffsetSeconds = 0;
        hasYear = hasMonth = hasDay = hasYearDay = hasWeekDay = true;
        hasCenturyOnly = hasYearOfCenturyOnly = false;
        return true;
    }

    private bool ReadUtcOffset()
    {
        bool isEast = Peek() == '+';
        if (!isEast && Peek() != '-')
        {
            return false;
        }

        Position++;
        int start = Position;
        int value = ReadDigits(4);
        long seconds = ((value / 100 * 60) + (value % 100)) * 60L;
        utcOffsetSeconds = isEast ? seconds : -seconds;
        return Position == start + 4;
    }

    private bool ReadZoneName()
    {
        int start = Position;
        while (char.IsAsciiLetterUpper(Peek()))
        {
            Position++;
        }

        int length = Position - start;
        Position = start;
        if (MatchZoneName("GMT", length))
        {
            utcOffsetSeconds = 0;
            return true;
        }

        return MatchZoneName(library.LocalZone.StandardName, length) || MatchZoneName(library.LocalZone.DaylightName, length);
    }

    private bool MatchZoneName(string name, int length) => name.Length == length && Remainder.StartsWith(name, StringComparison.Ordinal) && MatchWord(name);

    /// <summary>Works out the parts of the date no conversion read, once a year was.</summary>
    /// <returns>Whether the week and day read are in the year.</returns>
    private bool TryCompleteDate()
    {
        if (!hasYear)
        {
            return true;
        }

        if (week is { } read && !HasDate)
        {
            if (!TryYearDayOfWeek(read.Number, read.FirstDayOfWeek, read.IsIso))
            {
                return false;
            }

            hasYearDay = true;
        }

        if (hasYearDay)
        {
            FillInMonthAndDay();
        }

        return true;
    }

    private bool TryYearDayOfWeek(int number, int firstDayOfWeek, bool isIso)
    {
        int firstWeekDay = JqCalendar.DayOfWeek(JqCalendar.DaysFromCivil(Time.FullYear, 1, 1));
        if (number == 0 && firstWeekDay == firstDayOfWeek)
        {
            return false;
        }

        int weekDay = hasWeekDay ? Time.WeekDay : firstDayOfWeek;
        Time.YearDay = FirstWeekStart(firstWeekDay, firstDayOfWeek, isIso) + ((number - 1) * 7) + ((weekDay - firstDayOfWeek + 7) % 7);
        return Time.YearDay >= 0;
    }

    /// <summary>The day of the year week 1 starts on, which for ISO 8601 weeks can be before the year.</summary>
    private static int FirstWeekStart(int firstWeekDay, int firstDayOfWeek, bool isIso)
    {
        int start = (7 - firstWeekDay + firstDayOfWeek) % 7;
        return isIso && firstWeekDay is > 1 and <= 4 ? start - 7 : start;
    }

    private void MoveYearDayIntoItsYear()
    {
        int daysInYear = JqCalendar.DaysInYear(Time.FullYear);
        if (!hasMonth && Time.YearDay >= daysInYear)
        {
            Time.YearDay -= daysInYear;
            Time.Year++;
        }
    }

    private void FillInMonthAndDay()
    {
        MoveYearDayIntoItsYear();
        int month = 11;
        while (!hasMonth && JqCalendar.DayOfYear(Time.FullYear, month + 1, 1) > Time.YearDay)
        {
            month--;
        }

        Time.Month = hasMonth ? Time.Month : month;
        Time.Day = hasDay ? Time.Day : Time.YearDay - JqCalendar.DayOfYear(Time.FullYear, Time.Month + 1, 1) + 1;
    }
}
