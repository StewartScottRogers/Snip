using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

/// <summary>
/// parsedatetime 2.6's <c>__init__.py</c> <c>Constants</c> as agate builds it,
/// <c>Constants(localeID=None)</c> with PyICU absent: the <c>pdtLocale_en</c> tables, the default
/// settings, the regular expressions <c>__init__</c> builds from them, <c>daysInMonth</c> and
/// <c>getSource</c>.
/// </summary>
public sealed class ParseDateTimeConstants
{
    /// <summary><c>re_option = re.IGNORECASE + re.VERBOSE</c>, with an invariant culture for case.</summary>
    public const RegexOptions ReOption =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    private readonly TimeProvider timeProvider;
    private readonly List<int> leapYears = [.. Enumerable.Range(0, 49).Select(static step => 1904 + (4 * step))];
    private readonly ConcurrentDictionary<string, Regex> compiled = new(StringComparer.Ordinal);

    /// <summary>Builds the constants with the system clock for <c>time.localtime()</c>.</summary>
    public ParseDateTimeConstants()
        : this(TimeProvider.System)
    {
    }

    /// <summary>
    /// <c>Constants.__init__(localeID=None, usePyICU=True, fallbackLocales=['en_US'])</c>: with no
    /// PyICU, <c>usePyICU</c> turns false and the locale falls back to <c>'en_US'</c>.
    /// </summary>
    /// <param name="timeProvider">The clock and local time zone <c>time.localtime()</c> reads.</param>
    public ParseDateTimeConstants(TimeProvider timeProvider)
    {
        this.timeProvider = timeProvider;
        BuildLocaleValues();
        (Am, Pm) = InitSymbols(Locale.Meridian);
        CreSource = BuildPatterns(Locale.ReValues, Locale.DateSep);
    }

    /// <summary>
    /// Gets the clock and local time zone that <c>time.localtime()</c> and <c>time.gmtime()</c> read
    /// for these constants and for the calendar built over them.
    /// </summary>
    public TimeProvider TimeProvider => timeProvider;

    /// <summary>Gets <c>localeID</c>: <c>None</c> is not in <c>pdtLocales</c>, so the first fallback, <c>'en_US'</c>.</summary>
    public string LocaleId { get; } = "en_US";

    /// <summary>Gets <c>fallbackLocales</c>.</summary>
    public IReadOnlyList<string> FallbackLocales { get; } = ["en_US"];

    /// <summary>Gets <c>locale</c>: <c>pdtLocales['en_US']</c>, extended by <c>__init__</c>.</summary>
    public ParseDateTimeLocale Locale { get; } = new();

    /// <summary>Gets a value indicating whether PyICU is used: <c>get_icu</c> finds none, so false.</summary>
    public bool UsePyIcu { get; }

    /// <summary>Gets <c>_leapYears</c>: <c>range(1904, 2097, 4)</c>, extended by <see cref="DaysInMonth"/>.</summary>
    public IReadOnlyList<int> LeapYears => leapYears;

    /// <summary>Gets <c>Second</c>.</summary>
    public int Second { get; } = 1;

    /// <summary>Gets <c>Minute</c>: 60 seconds.</summary>
    public int Minute { get; } = 60;

    /// <summary>Gets <c>Hour</c>: 3600 seconds.</summary>
    public int Hour { get; } = 3600;

    /// <summary>Gets <c>Day</c>: 86400 seconds.</summary>
    public int Day { get; } = 86400;

    /// <summary>Gets <c>Week</c>: 604800 seconds.</summary>
    public int Week { get; } = 604800;

    /// <summary>Gets <c>Month</c>: 2592000 seconds, 30 days.</summary>
    public int Month { get; } = 2592000;

    /// <summary>Gets <c>Year</c>: 31536000 seconds, 365 days.</summary>
    public int Year { get; } = 31536000;

    /// <summary>Gets <c>_DaysInMonthList</c>.</summary>
    public IReadOnlyList<int> DaysInMonthList { get; } = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];

    /// <summary>Gets <c>rangeSep</c>.</summary>
    public string RangeSep { get; } = "-";

    /// <summary>Gets <c>BirthdayEpoch</c>: a two-digit year below it is 20xx, at or above it 19xx.</summary>
    public int BirthdayEpoch { get; } = 50;

    /// <summary>Gets a value indicating whether a parsed time starts from the source time, <c>StartTimeFromSourceTime</c>.</summary>
    public bool StartTimeFromSourceTime { get; }

    /// <summary>Gets <c>StartHour</c>.</summary>
    public int StartHour { get; } = 9;

    /// <summary>Gets <c>YearParseStyle</c>.</summary>
    public int YearParseStyle { get; } = 1;

    /// <summary>Gets <c>DOWParseStyle</c>.</summary>
    public int DowParseStyle { get; } = 1;

    /// <summary>Gets a value indicating whether the current day of the week parses as today, <c>CurrentDOWParseStyle</c>.</summary>
    public bool CurrentDowParseStyle { get; }

    /// <summary>Gets <c>am</c>, as <c>_initSymbols</c> builds it: <c>['AM', 'A', 'A.M.', 'am', 'a', 'a.m.']</c>.</summary>
    public IReadOnlyList<string> Am { get; }

    /// <summary>Gets <c>pm</c>, as <c>_initSymbols</c> builds it: <c>['PM', 'P', 'P.M.', 'pm', 'p', 'p.m.']</c>.</summary>
    public IReadOnlyList<string> Pm { get; }

    /// <summary>
    /// Gets <c>cre_source</c>: each <c>CRE_*</c> name and the Python pattern (<c>RE_*</c>,
    /// <c>DATERNG*</c>, <c>TIMERNG*</c>) it compiles, in <c>__init__</c>'s order.
    /// </summary>
    public OrderedDictionary<string, string> CreSource { get; }

    /// <summary>
    /// <c>__getattr__</c> for a <c>CRE_*</c> name: the pattern compiled with <see cref="ReOption"/>
    /// on first use and kept, raising <c>AttributeError(name)</c> for any other name.
    /// </summary>
    /// <param name="name">A <c>cre_keys</c> name, such as <c>CRE_DATE3</c>.</param>
    /// <returns>The compiled pattern, translated by <see cref="PythonRegexPattern.ToDotNet"/>.</returns>
    /// <exception cref="PythonException">An <c>AttributeError</c> for a name not in <c>cre_keys</c>.</exception>
    public Regex Compiled(string name) => compiled.GetOrAdd(name, Compile, CreSource);

    /// <summary>
    /// Compiles <paramref name="name"/>'s <c>cre_source</c> pattern, raising <c>AttributeError(name)</c>
    /// for a name not in it. The cache is shared between threads, so the add is
    /// <see cref="ConcurrentDictionary{TKey, TValue}.GetOrAdd{TArg}"/>: two first uses may both compile,
    /// but every caller gets the one stored instance.
    /// </summary>
    private static Regex Compile(string name, OrderedDictionary<string, string> creSource)
    {
        if (!creSource.TryGetValue(name, out string? source))
        {
            throw new PythonException("AttributeError", name);
        }

        return new Regex(PythonRegexPattern.ToDotNet(source), ReOption);
    }

    /// <summary>
    /// <c>daysInMonth(month, year)</c>: the days in the month, a February in a leap year (by
    /// <c>calendar.isleap</c>, remembered in <see cref="LeapYears"/>) having 29, or <see langword="null"/>
    /// (None) for a month outside 1 to 12.
    /// </summary>
    /// <param name="month">The month, 1 to 12.</param>
    /// <param name="year">The year.</param>
    /// <returns>The number of days, or <see langword="null"/>.</returns>
    public int? DaysInMonth(int month, int year)
    {
        if (month <= 0 || month > 12)
        {
            return null;
        }

        int result = DaysInMonthList[month - 1];
        if (month != 2)
        {
            return result;
        }

        if (leapYears.Contains(year))
        {
            return result + 1;
        }

        if (IsLeap(year))
        {
            leapYears.Add(year);
            result++;
        }

        return result;
    }

    /// <summary>
    /// <c>getSource(sourceKey, sourceTime=None)</c>: the time of day a <c>re_sources</c> word names, its
    /// <c>hr</c>, <c>mn</c> and <c>sec</c> over the source time's, or <see langword="null"/> (None) for
    /// another word. A missing source time is <c>time.localtime()</c>.
    /// </summary>
    /// <param name="sourceKey">The word, such as <c>noon</c>.</param>
    /// <param name="sourceTime">The time to start from, or <see langword="null"/> for now.</param>
    /// <returns>The time, or <see langword="null"/>.</returns>
    public PythonStructTime? GetSource(string sourceKey, PythonStructTime? sourceTime = null)
    {
        if (!Locale.ReSources.TryGetValue(sourceKey, out IReadOnlyDictionary<string, int>? source))
        {
            return null;
        }

        PythonStructTime time = sourceTime ?? PythonStructTime.LocalTime(timeProvider);
        return time with
        {
            Year = source.GetValueOrDefault("yr", time.Year),
            Month = source.GetValueOrDefault("mth", time.Month),
            Day = source.GetValueOrDefault("dy", time.Day),
            Hour = source.GetValueOrDefault("hr", time.Hour),
            Minute = source.GetValueOrDefault("mn", time.Minute),
            Second = source.GetValueOrDefault("sec", time.Second),
        };
    }

    /// <summary>CPython's <c>calendar.isleap(year)</c>.</summary>
    private static bool IsLeap(int year) => year % 4 == 0 && (year % 100 != 0 || year % 400 == 0);

    /// <summary><c>_initSymbols(ptc)</c>: <c>am</c> and <c>pm</c> from the first two meridians.</summary>
    private static (IReadOnlyList<string> Am, IReadOnlyList<string> Pm) InitSymbols(IReadOnlyList<string> meridian)
    {
        return (Symbols(meridian[0]), Symbols(meridian[1]));

        static IReadOnlyList<string> Symbols(string xm)
        {
            string lxm = xm.ToLowerInvariant();
            return [xm, xm[..1], xm[0] + "." + xm[1] + ".", lxm, lxm[..1], lxm[0] + "." + lxm[1] + "."];
        }
    }

    /// <summary><c>_getLocaleDataAdjusted(localeData)</c>: each entry, split at <c>|</c>.</summary>
    private static IEnumerable<string> GetLocaleDataAdjusted(IEnumerable<string> localeData) =>
        localeData.SelectMany(static entry => entry.Split('|'));

    /// <summary><c>re_join(g)</c>: <c>'|'.join(re.escape(i) for i in g)</c>.</summary>
    private static string ReJoin(IEnumerable<string> items) => string.Join('|', items.Select(PythonRegexPattern.Escape));

    /// <summary><c>_buildOffsets(offsetDict, localeData, indexStart)</c>: each spelling's index from <paramref name="indexStart"/>.</summary>
    private static void BuildOffsets(OrderedDictionary<string, int> offsetDict, IReadOnlyList<string> localeData, int indexStart)
    {
        for (int index = 0; index < localeData.Count; index++)
        {
            foreach (string key in localeData[index].Split('|'))
            {
                offsetDict[key] = indexStart + index;
            }
        }
    }

    /// <summary>
    /// Python's <c>str.format</c> for parsedatetime's templates: <c>{name}</c> from
    /// <paramref name="values"/>, <c>{0}</c> and <c>{1}</c> from <paramref name="positional"/>, and
    /// <c>{{</c> and <c>}}</c> as single braces.
    /// </summary>
    private static string Format(string template, IReadOnlyDictionary<string, string> values, params string[] positional)
    {
        StringBuilder formatted = new(template.Length * 2);
        int index = 0;
        while (index < template.Length)
        {
            char character = template[index];
            if (IsDoubledBrace(template, index))
            {
                formatted.Append(character);
                index += 2;
            }
            else if (character == '{')
            {
                index = AppendField(template, index, formatted, values, positional);
            }
            else
            {
                formatted.Append(character);
                index++;
            }
        }

        return formatted.ToString();
    }

    /// <summary>Whether <c>{{</c> or <c>}}</c>, <c>str.format</c>'s escaped brace, starts at <paramref name="index"/>.</summary>
    private static bool IsDoubledBrace(string template, int index) =>
        template[index] is '{' or '}' && template[index + 1] == template[index];

    /// <summary>Appends the replacement field <c>{name}</c> or <c>{0}</c> at <paramref name="index"/> and returns the index after it.</summary>
    private static int AppendField(
        string template, int index, StringBuilder formatted, IReadOnlyDictionary<string, string> values, string[] positional)
    {
        int end = template.IndexOf('}', index);
        string field = template[(index + 1)..end];
        formatted.Append(int.TryParse(field, out int position) ? positional[position] : values[field]);
        return end + 1;
    }

    /// <summary><c>''.join(re.escape(s) for s in self.locale.dateSep + ['-', '.'])</c>.</summary>
    private static string DateSeparators(IReadOnlyList<string> dateSep)
    {
        StringBuilder separators = new();
        foreach (string separator in dateSep.Concat(["-", "."]))
        {
            separators.Append(PythonRegexPattern.Escape(separator));
        }

        return separators.ToString();
    }

    /// <summary>
    /// <c>__init__</c>'s <c>if self.locale is not None:</c> block: adds the joined month, day, offset,
    /// number, unit, modifier, source and time-component alternations to <c>re_values</c>, and fills
    /// <c>WeekdayOffsets</c> and <c>MonthOffsets</c>.
    /// </summary>
    private void BuildLocaleValues()
    {
        OrderedDictionary<string, string> reValues = Locale.ReValues;
        reValues["months"] = ReJoin(GetLocaleDataAdjusted(Locale.Months));
        reValues["shortmonths"] = ReJoin(GetLocaleDataAdjusted(Locale.ShortMonths));
        reValues["days"] = ReJoin(GetLocaleDataAdjusted(Locale.Weekdays));
        reValues["shortdays"] = ReJoin(GetLocaleDataAdjusted(Locale.ShortWeekdays));
        reValues["dayoffsets"] = ReJoin(Locale.DayOffsets.Keys);
        reValues["numbers"] = ReJoin(Locale.Numbers.Keys);
        reValues["decimal_mark"] = PythonRegexPattern.Escape(Locale.DecimalMark);

        // units.sort(key=len, reverse=True): a stable sort, longest first.
        List<string> units = [.. Locale.Units.Values.SelectMany(static spellings => spellings)];
        reValues["units"] = ReJoin(units.OrderByDescending(static unit => unit.Length));
        reValues["modifiers"] = ReJoin(Locale.Modifiers.Keys);
        reValues["sources"] = ReJoin(Locale.ReSources.Keys);
        reValues["timecomponents"] = ReJoin(Locale.TimeSep.Concat(Locale.Meridian));

        BuildOffsets(Locale.WeekdayOffsets, Locale.Weekdays, 0);
        BuildOffsets(Locale.WeekdayOffsets, Locale.ShortWeekdays, 0);
        BuildOffsets(Locale.MonthOffsets, Locale.Months, 1);
        BuildOffsets(Locale.MonthOffsets, Locale.ShortMonths, 1);
    }

    /// <summary>
    /// <c>__init__</c>'s patterns, <c>RE_DATE4</c> to <c>TIMERNG4</c>, as <c>cre_source</c> names them.
    /// The locale has a <c>meridian</c> value, so <c>RE_TIMEHMS2</c> and <c>RE_RTIMEHMS2</c> end with it.
    /// </summary>
    private static OrderedDictionary<string, string> BuildPatterns(OrderedDictionary<string, string> v, IReadOnlyList<string> dateSep)
    {
        string date4 = Format(
            """
            (?P<date>((
                (?P<day>\d\d?) (?P<suffix>{daysuffix})? (,)? (\s)*
            ) (?P<mthname> \b({months}|{shortmonths})\b )\s* (?P<year>\d\d (\d\d)? )? ))
            """, v);
        string date3 = Format(
            """
            (?P<date>
                (?:
                    (?:^|\s+) (?P<mthname> {months}|{shortmonths} )\b
                    |
                    (?:^|\s+) (?P<day>[1-9]|[012]\d|3[01]) (?P<suffix>{daysuffix}|)\b (?!\s*(?:{timecomponents}))
                    |
                    ,?\s+ (?P<year>\d\d(?:\d\d|))\b (?!\s*(?:{timecomponents}))
                ){{1,3}}
                (?(mthname)|$-^)
            )
            """, v);
        string month = Format(
            """
            (\s+|^) (?P<month> ( (?P<mthname> \b({months}|{shortmonths})\b ) (\s* (?P<year>(\d{{4}})) )? ) ) (?=\s+|$|[^\w])
            """, v);
        string weekday = Format(@"\b (?: {days}|{shortdays} ) \b", v);
        string number = Format(@"(\b(?:{numbers})\b|\d+(?:{decimal_mark}\d+|))", v);
        string special = Format(@"(?P<special>^[{specials}]+)\s+", v);
        string unitsOnly = Format(@"\b({units})\b", v);
        string units = Format(
            @"\b(?P<qty> -? (?:\d+(?:{decimal_mark}\d+|)|(?:{numbers})\b)\s* (?P<units>{units}) )\b", v);
        string qunits = Format(
            @"\b(?P<qty> -? (?:\d+(?:{decimal_mark}\d+|)|(?:{numbers})\s+)\s* (?P<qunits>{qunits}) )\b", v);
        string modifier = Format(@"\b(?: {modifiers} )\b", v);
        string timeHms = Format(
            """
            ([\s(\["'-]|^) (?P<hours>\d\d?) (?P<tsep>{timeseparator}|) (?P<minutes>\d\d) (?:(?P=tsep) (?P<seconds>\d\d (?:[\.,]\d+)? ) )?\b
            """, v);
        string timeHms2 = Format(
            """
            ([\s(\["'-]|^) (?P<hours>\d\d?) (?: (?P<tsep>{timeseparator}|) (?P<minutes>\d\d?) (?:(?P=tsep) (?P<seconds>\d\d? (?:[\.,]\d+)? ) )? )?
            """, v) + Format(@"\s*(?P<meridian>{meridian})\b", v);
        const string NlpPrefix = @"\b(?P<nlp_prefix> (on) (\s)+1 | (at|in) (\s)+2 | (in) (\s)+3 )";
        string dateSeps = DateSeparators(dateSep);
        string date = Format(
            """
            ([\s(\["'-]|^) (?P<date> \d\d?[{0}]\d\d?(?:[{0}]\d\d(?:\d\d)?)? | \d{{4}}[{0}]\d\d?[{0}]\d\d? ) \b
            """, v, dateSeps);
        string date2 = Format(@"[{0}]", v, dateSeps);
        string day = Format(@"\b (?: {dayoffsets} ) \b", v);
        string day2 = Format(@"(?P<day>\d\d?) (?P<suffix>{daysuffix})? ", v);
        string time = Format(@"\b (?: {sources} ) \b", v);
        const string Remaining = @"\s+";
        string rtimeHms = Format(@"(\s*|^) (\d\d?){timeseparator} (\d\d) ({timeseparator}(\d\d))? (\s*|$)", v);
        string rtimeHms2 = Format(@"(\s*|^) (\d\d?) ({timeseparator}(\d\d?))? ({timeseparator}(\d\d?))?", v)
            + Format(@"\s*({meridian})", v);
        string rdate = @"(\d+([" + dateSeps + @"]\d+)+)";
        string rdate3 = Format(@"( ( ( \b({months})\b )\s* ( (\d\d?) (\s?|{daysuffix}|$)+ )? (,\s*\d{{4}})? ) )", v);

        return new OrderedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["CRE_SPECIAL"] = special,
            ["CRE_NUMBER"] = number,
            ["CRE_UNITS"] = units,
            ["CRE_UNITS_ONLY"] = unitsOnly,
            ["CRE_QUNITS"] = qunits,
            ["CRE_MODIFIER"] = modifier,
            ["CRE_TIMEHMS"] = timeHms,
            ["CRE_TIMEHMS2"] = timeHms2,
            ["CRE_DATE"] = date,
            ["CRE_DATE2"] = date2,
            ["CRE_DATE3"] = date3,
            ["CRE_DATE4"] = date4,
            ["CRE_MONTH"] = month,
            ["CRE_WEEKDAY"] = weekday,
            ["CRE_DAY"] = day,
            ["CRE_DAY2"] = day2,
            ["CRE_TIME"] = time,
            ["CRE_REMAINING"] = Remaining,
            ["CRE_RTIMEHMS"] = rtimeHms,
            ["CRE_RTIMEHMS2"] = rtimeHms2,
            ["CRE_RDATE"] = rdate,
            ["CRE_RDATE3"] = rdate3,
            ["CRE_TIMERNG1"] = Format(@"{0}\s*{rangeseparator}\s*{0}", v, rtimeHms2),
            ["CRE_TIMERNG2"] = Format(@"{0}\s*{rangeseparator}\s*{0}", v, rtimeHms),
            ["CRE_TIMERNG3"] = Format(@"\d\d?\s*{rangeseparator}\s*{0}", v, rtimeHms2),
            ["CRE_TIMERNG4"] = Format(@"{0}\s*{rangeseparator}\s*{1}", v, rtimeHms, rtimeHms2),
            ["CRE_DATERNG1"] = Format(@"{0}\s*{rangeseparator}\s*{0}", v, rdate),
            ["CRE_DATERNG2"] = Format(@"{0}\s*{rangeseparator}\s*{0}", v, rdate3),
            ["CRE_DATERNG3"] = Format(@"{0}\s*{rangeseparator}\s*(\d\d?)\s*(rd|st|nd|th)?", v, rdate3),
            ["CRE_NLP_PREFIX"] = NlpPrefix,
        };
    }
}
