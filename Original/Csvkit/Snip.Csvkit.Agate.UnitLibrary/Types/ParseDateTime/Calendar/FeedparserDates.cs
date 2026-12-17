using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;

/// <summary>
/// parsedatetime 2.6's <c>__init__.py</c> lines 74-245, copied from Universal Feedparser
/// ("Copyright (c) 2002-2006, Mark Pilgrim, All rights reserved."): <c>_extract_date</c>,
/// <c>_extract_time</c>, <c>_pop_time_accuracy</c>, <c>_parse_date_w3dtf</c> and
/// <c>_parse_date_rfc822</c>, with CPython 3.14's <c>email.utils.parsedate_tz</c>
/// (<c>Lib/email/_parseaddr.py</c>) that <c>_parse_date_rfc822</c> ends in.
/// </summary>
internal static class FeedparserDates
{
    /// <summary><c>sys.get_int_max_str_digits()</c>'s default: <c>int()</c> raises <c>ValueError</c> past it.</summary>
    private const int IntMaxStrDigits = 4300;

    /// <summary><c>__closure_parse_date_w3dtf</c>'s <c>__datetime_re</c>, <c>'%s(?:T%s)?' % (__date_re, __time_re)</c>, anchored as <c>re.match</c> is.</summary>
    private static readonly Regex DateTimeW3dtf = new(
        @"\A(?<year>\d\d\d\d)(?:(?<dsep>-|)(?:(?<julian>\d\d\d)|(?<month>\d\d)(?:\k<dsep>(?<day>\d\d))?))?"
        + @"(?:T(?<hours>\d\d)(?<tsep>:|)(?<minutes>\d\d)(?:\k<tsep>(?<seconds>\d\d(?:[.,]\d+)?))?"
        + @"(?<tzd>[-+](?<tzdhours>\d\d)(?::?(?<tzdminutes>\d\d))|Z))?",
        RegexOptions.CultureInvariant);

    /// <summary>Every UTF-16 unit <c>str.isspace()</c> is true for; all of Python's whitespace is in the BMP.</summary>
    private static readonly char[] PythonWhiteSpace =
        [.. Enumerable.Range(0, char.MaxValue + 1).Select(static code => (char)code).Where(PythonStrings.IsWhiteSpace)];

    /// <summary><c>_daynames</c> (line 220), the same names as <c>email._parseaddr._daynames</c>.</summary>
    private static readonly HashSet<string> DayNames = new(["mon", "tue", "wed", "thu", "fri", "sat", "sun"], StringComparer.Ordinal);

    /// <summary><c>email._parseaddr._monthnames</c>, a list whose <c>index</c> gives the month.</summary>
    private static readonly string[] MonthNames =
    [
        "jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec",
        "january", "february", "march", "april", "may", "june", "july", "august", "september", "october", "november", "december",
    ];

    /// <summary><c>email._parseaddr._timezones</c>.</summary>
    private static readonly Dictionary<string, int> TimeZones = new(StringComparer.Ordinal)
    {
        ["UT"] = 0,
        ["UTC"] = 0,
        ["GMT"] = 0,
        ["Z"] = 0,
        ["AST"] = -400,
        ["ADT"] = -300,
        ["EST"] = -500,
        ["EDT"] = -400,
        ["CST"] = -600,
        ["CDT"] = -500,
        ["MST"] = -700,
        ["MDT"] = -600,
        ["PST"] = -800,
        ["PDT"] = -700,
    };

    /// <summary>
    /// <c>_extract_date(m)</c> (lines 78-114). A two-digit year takes <c>time.gmtime()</c>'s century; a
    /// year before 1000 gives <c>(0, 0, 0)</c>. A Julian day raises the <c>TypeError</c> that
    /// <c>time.mktime</c> raises on the float month <c>julian / 30 + 1</c> makes.
    /// </summary>
    /// <param name="match">A match of the W3C-DTF pattern.</param>
    /// <param name="timeProvider">The clock <c>time.gmtime()</c> reads.</param>
    /// <returns><c>(year, month, day)</c>.</returns>
    /// <exception cref="PythonException">The <c>TypeError</c> of a Julian day.</exception>
    public static (int Year, int Month, int Day) ExtractDate(Match match, TimeProvider timeProvider)
    {
        int year = ToInt(match.Groups["year"].Value);
        if (year < 100)
        {
            year = (100 * (timeProvider.GetUtcNow().Year / 100)) + year;
        }

        if (year < 1000)
        {
            return (0, 0, 0);
        }

        if (match.Groups["julian"].Value.Length > 0)
        {
            throw new PythonException("TypeError", "'float' object cannot be interpreted as an integer");
        }

        Group month = match.Groups["month"];
        if (!month.Success)
        {
            return (year, 1, 1);
        }

        string day = match.Groups["day"].Value;
        return (year, ToInt(month.Value), day.Length > 0 ? ToInt(day) : 1);
    }

    /// <summary><c>_extract_time(m)</c> (lines 121-135): seconds lose their fraction.</summary>
    /// <param name="match">A match of the W3C-DTF pattern, or <see langword="null"/> for <c>None</c>.</param>
    /// <returns><c>(hours, minutes, seconds)</c>.</returns>
    public static (int Hours, int Minutes, int Seconds) ExtractTime(Match? match)
    {
        if (match is null)
        {
            return (0, 0, 0);
        }

        string hours = match.Groups["hours"].Value;
        if (hours.Length == 0)
        {
            return (0, 0, 0);
        }

        int minutes = ToInt(match.Groups["minutes"].Value);
        string seconds = match.Groups["seconds"].Value;
        int wholeSeconds = seconds.Length > 0 ? ToInt(seconds.Replace(',', '.').Split('.', 2)[0]) : 0;
        return (ToInt(hours), minutes, wholeSeconds);
    }

    /// <summary><c>_pop_time_accuracy(m, ctx)</c> (lines 138-146): each time group matched adds its accuracy.</summary>
    /// <param name="match">A match with <c>hours</c>, <c>minutes</c> and <c>seconds</c> groups, or <see langword="null"/>.</param>
    /// <param name="context">The context to update.</param>
    public static void PopTimeAccuracy(Match? match, ParseDateTimeContext context)
    {
        if (match is null)
        {
            return;
        }

        UpdateWhenMatched(match, "hours", context, ParseDateTimeContext.AccuracyHour);
        UpdateWhenMatched(match, "minutes", context, ParseDateTimeContext.AccuracyMinute);
        UpdateWhenMatched(match, "seconds", context, ParseDateTimeContext.AccuracySecond);
    }

    /// <summary>
    /// <c>_parse_date_w3dtf(dateString)</c> (lines 182-186): <see langword="null"/> unless the whole
    /// string matches, otherwise <c>_extract_date(m) + _extract_time(m) + (0, 0, 0)</c>.
    /// </summary>
    /// <param name="dateString">The text to parse.</param>
    /// <param name="timeProvider">The clock <c>time.gmtime()</c> reads.</param>
    /// <returns>The time tuple, or <see langword="null"/> for <c>None</c>.</returns>
    public static PythonStructTime? ParseDateW3dtf(string dateString, TimeProvider timeProvider)
    {
        Match match = DateTimeW3dtf.Match(dateString);
        if (!match.Success || match.Value != dateString)
        {
            return null;
        }

        (int year, int month, int day) = ExtractDate(match, timeProvider);
        (int hours, int minutes, int seconds) = ExtractTime(match);
        return new PythonStructTime(year, month, day, hours, minutes, seconds, 0, 0, 0);
    }

    /// <summary>
    /// <c>_parse_date_rfc822(dateString)</c> (lines 226-242): drops a day name, splits a <c>+zone</c>
    /// from the time, appends <c>' 00:00:00 GMT'</c> to a short date and hands it to
    /// <c>email.utils.parsedate_tz</c>. An empty string raises <c>IndexError</c> on <c>data[0]</c>.
    /// </summary>
    /// <param name="dateString">The text to parse.</param>
    /// <returns><c>parsedate_tz</c>'s ten-tuple, or <see langword="null"/> for <c>None</c>.</returns>
    /// <exception cref="PythonException"><c>IndexError</c> for no words; <c>OverflowError</c> as <see cref="ParseDateTz"/>.</exception>
    public static (PythonStructTime Time, BigInteger TimeZoneOffset)? ParseDateRfc822(string dateString)
    {
        List<string> data = SplitWhitespace(dateString);
        if (data.Count == 0)
        {
            throw new PythonException("IndexError", "list index out of range");
        }

        if (IsRfc822DayName(data[0]))
        {
            data.RemoveAt(0);
        }

        if (data.Count == 4)
        {
            dateString = JoinWithZoneSplit(data);
        }

        return ParseDateTz(data.Count < 5 ? dateString + " 00:00:00 GMT" : dateString);
    }

    /// <summary>
    /// <c>email.utils.parsedate_tz(data)</c>: <c>_parsedate_tz</c> with a <c>None</c> offset made 0.
    /// The fields go into a <c>struct_time</c> of C ints, so a field past a C int raises the
    /// <c>OverflowError</c> CPython's <c>"i"</c> argument converter raises on it (ADR-0101).
    /// </summary>
    /// <param name="data">The text to parse.</param>
    /// <returns><c>(yy, mm, dd, thh, tmm, tss, 0, 1, -1)</c> and the offset in seconds, or <see langword="null"/>.</returns>
    /// <exception cref="PythonException">An <c>OverflowError</c> for a field past a C int.</exception>
    public static (PythonStructTime Time, BigInteger TimeZoneOffset)? ParseDateTz(string data)
    {
        if (data.Length == 0)
        {
            return null;
        }

        List<string> fields = SplitWhitespace(data);
        if (fields.Count == 0)
        {
            return null;
        }

        SkipDayName(fields);
        fields = SplitRfc850Date(fields);
        SplitTimeZoneFromTime(fields);
        return fields.Count < 5 ? null : ParseFields(fields[0], fields[1], fields[2], fields[3], fields[4]);
    }

    /// <summary>
    /// <c>int(text)</c> on a <c>str</c>: an optional sign, then Unicode decimal digits with single
    /// underscores between them; <see langword="null"/> for the <c>ValueError</c>, also past
    /// 4,300 digits.
    /// </summary>
    /// <param name="text">The text, holding no whitespace.</param>
    /// <returns>The integer, or <see langword="null"/>.</returns>
    internal static BigInteger? ParsePythonInt(string text)
    {
        bool negative = text.StartsWith('-');
        int start = text.StartsWith('+') || negative ? 1 : 0;
        BigInteger? magnitude = ParseUnsignedDigits(text[start..]);
        return negative ? -magnitude : magnitude;
    }

    /// <summary>
    /// CPython's <c>"i"</c> converter: a C int, or <c>OverflowError</c> as <c>PyLong_AsLong</c> and the
    /// range check raise it (a 64-bit C long, as on Linux and macOS).
    /// </summary>
    /// <param name="value">The Python int.</param>
    /// <returns>The value as a C int.</returns>
    /// <exception cref="PythonException">The <c>OverflowError</c> for a value past a C int.</exception>
    internal static int ToCInt(BigInteger value)
    {
        if (value > long.MaxValue || value < long.MinValue)
        {
            throw new PythonException("OverflowError", "Python int too large to convert to C long");
        }

        if (value > int.MaxValue)
        {
            throw new PythonException("OverflowError", "signed integer is greater than maximum");
        }

        if (value < int.MinValue)
        {
            throw new PythonException("OverflowError", "signed integer is less than minimum");
        }

        return (int)value;
    }

    /// <summary><c>int()</c>'s digits after the sign: <see langword="null"/> unless decimal digits with single underscores between them, at most 4,300.</summary>
    private static BigInteger? ParseUnsignedDigits(string text)
    {
        Rune[] runes = [.. text.EnumerateRunes()];
        if (runes.Length == 0 || !runes.Index().All(entry => IsDigitAt(runes, entry.Index) || IsSeparatorAt(runes, entry.Index)))
        {
            return null;
        }

        Rune[] digits = [.. runes.Where(static rune => rune.Value != '_')];
        return digits.Length > IntMaxStrDigits
            ? null
            : digits.Aggregate(BigInteger.Zero, static (value, rune) => (value * 10) + (int)Rune.GetNumericValue(rune));
    }

    /// <summary>Whether <paramref name="index"/> is inside <paramref name="runes"/> and holds a Unicode decimal digit.</summary>
    private static bool IsDigitAt(Rune[] runes, int index) =>
        (uint)index < (uint)runes.Length && Rune.GetUnicodeCategory(runes[index]) == UnicodeCategory.DecimalDigitNumber;

    /// <summary>Whether <paramref name="index"/> holds an underscore with a digit on each side.</summary>
    private static bool IsSeparatorAt(Rune[] runes, int index) =>
        runes[index].Value == '_' && IsDigitAt(runes, index - 1) && IsDigitAt(runes, index + 1);

    /// <summary><c>_parse_date_rfc822</c> line 230: a first word ending in a comma or dot, or a day name.</summary>
    private static bool IsRfc822DayName(string word) =>
        word[^1] is ',' or '.' || DayNames.Contains(PythonStrings.Lower(word));

    /// <summary><c>_parse_date_rfc822</c> lines 232-238: the fourth word split at its first <c>'+'</c> (or a dummy zone), the words joined by spaces.</summary>
    private static string JoinWithZoneSplit(List<string> data)
    {
        string[] s = data[3].Split('+', 2);
        data.RemoveAt(3);
        data.AddRange(s.Length == 2 ? s : [s[0], string.Empty]);
        return string.Join(' ', data);
    }

    /// <summary><c>int()</c> on text the W3C-DTF pattern matched as <c>\d</c> digits.</summary>
    private static int ToInt(string digits) => (int)ParsePythonInt(digits)!.Value;

    private static void UpdateWhenMatched(Match match, string group, ParseDateTimeContext context, int accuracy)
    {
        if (match.Groups[group].Value.Length > 0)
        {
            context.UpdateAccuracy(accuracy);
        }
    }

    /// <summary><c>str.split()</c>: the runs of text between Python whitespace.</summary>
    private static List<string> SplitWhitespace(string text) =>
        [.. text.Split(PythonWhiteSpace, StringSplitOptions.RemoveEmptyEntries)];

    /// <summary><c>_parsedate_tz</c>: skips a day name, or keeps what follows the last comma of the first word.</summary>
    private static void SkipDayName(List<string> data)
    {
        if (data[0].EndsWith(',') || DayNames.Contains(PythonStrings.Lower(data[0])))
        {
            data.RemoveAt(0);
            return;
        }

        int comma = data[0].LastIndexOf(',');
        if (comma >= 0)
        {
            data[0] = data[0][(comma + 1)..];
        }
    }

    /// <summary><c>_parsedate_tz</c>: three words whose first is <c>dd-mm-yy</c> (RFC 850) become five.</summary>
    private static List<string> SplitRfc850Date(List<string> data)
    {
        if (data.Count == 3)
        {
            string[] stuff = data[0].Split('-');
            if (stuff.Length == 3)
            {
                return [.. stuff, .. data.Skip(1)];
            }
        }

        return data;
    }

    /// <summary><c>_parsedate_tz</c>: four words split a signed zone off the time, or gain a dummy zone.</summary>
    private static void SplitTimeZoneFromTime(List<string> data)
    {
        if (data.Count != 4)
        {
            return;
        }

        string s = data[3];
        int sign = s.IndexOf('+');
        if (sign == -1)
        {
            sign = s.IndexOf('-');
        }

        if (sign > 0)
        {
            data[3] = s[..sign];
            data.Add(s[sign..]);
        }
        else
        {
            data.Add(string.Empty);
        }
    }

    /// <summary><c>_parsedate_tz</c> from <c>[dd, mm, yy, tm, tz] = data</c> on.</summary>
    private static (PythonStructTime Time, BigInteger TimeZoneOffset)? ParseFields(string dd, string mm, string yy, string tm, string tz)
    {
        if (new[] { dd, mm, yy }.Any(static field => field.Length == 0) || ResolveMonth(ref dd, mm) is not int month)
        {
            return null;
        }

        return ParseAfterMonth(dd.EndsWith(',') ? dd[..^1] : dd, month, yy, tm, tz);
    }

    /// <summary><c>_parsedate_tz</c> from <c>i = yy.find(':')</c> on: a year holding the clock swaps with it.</summary>
    private static (PythonStructTime Time, BigInteger TimeZoneOffset)? ParseAfterMonth(string dd, int month, string yy, string tm, string tz)
    {
        if (yy.IndexOf(':') > 0)
        {
            (yy, tm) = (tm, yy);
        }

        return ParseYearOnward(dd, month, yy, tm, tz);
    }

    /// <summary><c>_parsedate_tz</c> from <c>if yy[-1] == ','</c> on: the year's comma, a year swapped with the zone, the clock.</summary>
    private static (PythonStructTime Time, BigInteger TimeZoneOffset)? ParseYearOnward(string dd, int month, string yy, string tm, string tz)
    {
        if (yy.EndsWith(','))
        {
            yy = yy[..^1];
            if (yy.Length == 0)
            {
                return null;
            }
        }

        if (CharUnicodeInfo.GetDigitValue(yy, 0) < 0)
        {
            (yy, tz) = (tz, yy);
        }

        return ParseNumbers(dd, month, yy, SplitClock(tm.EndsWith(',') ? tm[..^1] : tm), tz);
    }

    /// <summary><c>_parsedate_tz</c>: the month number of <paramref name="mm"/>, or of <paramref name="dd"/> with the two swapped.</summary>
    private static int? ResolveMonth(ref string dd, string mm)
    {
        mm = PythonStrings.Lower(mm);
        if (!MonthNames.Contains(mm))
        {
            (dd, mm) = (mm, PythonStrings.Lower(dd));
            if (!MonthNames.Contains(mm))
            {
                return null;
            }
        }

        int number = Array.IndexOf(MonthNames, mm) + 1;
        return number > 12 ? number - 12 : number;
    }

    /// <summary><c>_parsedate_tz</c>: <c>tm.split(':')</c>, or <c>tm.split('.')</c> for a lone word with a dot, as <c>[thh, tmm, tss]</c>.</summary>
    private static string[]? SplitClock(string tm)
    {
        string[] parts = tm.Split(':');
        return ClockParts(parts.Length == 1 && tm.Contains('.') ? tm.Split('.') : parts);
    }

    /// <summary><c>_parsedate_tz</c>: two parts take <c>tss = 0</c>, three are kept, any other count gives <c>None</c>.</summary>
    private static string[]? ClockParts(string[] parts) => parts.Length switch
    {
        2 => [parts[0], parts[1], "0"],
        3 => parts,
        _ => null,
    };

    /// <summary><c>_parsedate_tz</c>'s <c>int()</c> calls (any <c>ValueError</c> gives <c>None</c>), the two-digit year and the zone.</summary>
    private static (PythonStructTime Time, BigInteger TimeZoneOffset)? ParseNumbers(string dd, int month, string yy, string[]? clock, string tz)
    {
        if (clock is null || ParseAll([yy, dd, .. clock]) is not BigInteger[] numbers)
        {
            return null;
        }

        BigInteger year = numbers[0] < 100 ? numbers[0] + (numbers[0] > 68 ? 1900 : 2000) : numbers[0];
        PythonStructTime time = new(
            ToCInt(year), month, ToCInt(numbers[1]), ToCInt(numbers[2]), ToCInt(numbers[3]), ToCInt(numbers[4]), 0, 1, -1);
        return (time, TimeZoneOffset(tz) ?? BigInteger.Zero);
    }

    /// <summary><c>int()</c> of each text, or <see langword="null"/> when any raises <c>ValueError</c>.</summary>
    private static BigInteger[]? ParseAll(string[] texts)
    {
        BigInteger?[] parsed = [.. texts.Select(ParsePythonInt)];
        return parsed.Any(static value => value is null) ? null : [.. parsed.Select(static value => value!.Value)];
    }

    /// <summary>
    /// <c>_parsedate_tz</c>'s <c>tzoffset</c> in seconds, <see langword="null"/> for <c>None</c>.
    /// <c>tz.upper()</c> is the invariant upper case; <c>_evalDT</c> drops the offset.
    /// </summary>
    private static BigInteger? TimeZoneOffset(string tz)
    {
        tz = tz.ToUpperInvariant();
        BigInteger? offset = TimeZones.TryGetValue(tz, out int known) ? known : NumericTimeZone(tz);
        return offset is BigInteger value && value != 0 ? ToSeconds(value) : offset;
    }

    /// <summary><c>int(tz)</c>, with <c>-0000</c> (an explicit unknown zone) as <c>None</c>.</summary>
    private static BigInteger? NumericTimeZone(string tz)
    {
        BigInteger? offset = ParsePythonInt(tz);
        return offset == 0 && tz.StartsWith('-') ? null : offset;
    }

    /// <summary><c>tzsign * ((tzoffset // 100) * 3600 + (tzoffset % 100) * 60)</c>: <c>-0500</c> is -18000.</summary>
    private static BigInteger ToSeconds(BigInteger offset)
    {
        BigInteger magnitude = BigInteger.Abs(offset);
        return offset.Sign * (((magnitude / 100) * 3600) + ((magnitude % 100) * 60));
    }
}
