using System.Numerics;

namespace Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

/// <summary>
/// parsedatetime 2.6's <c>pdt_locales/base.py</c> as <c>pdt_locales/en_US.py</c> (<c>pdtLocale_en</c>)
/// overrides it: <c>localeID = 'en_US'</c>, <c>uses24 = False</c>. Each instance is a fresh copy of
/// the module, which <see cref="ParseDateTimeConstants"/> then extends as <c>Constants.__init__</c> does.
/// </summary>
public sealed class ParseDateTimeLocale
{
    /// <summary><c>locale_keys</c>: the attributes <c>Constants.__getattr__</c> reads from the locale.</summary>
    public static readonly IReadOnlySet<string> LocaleKeys = new HashSet<string>(StringComparer.Ordinal)
    {
        "MonthOffsets", "Months", "WeekdayOffsets", "Weekdays",
        "dateFormats", "dateSep", "dayOffsets", "dp_order",
        "localeID", "meridian", "Modifiers", "re_sources", "re_values",
        "shortMonths", "shortWeekdays", "timeFormats", "timeSep", "units",
        "uses24", "usesMeridian", "numbers", "decimal_mark", "small",
        "magnitude", "ignore",
    };

    /// <summary>Gets <c>localeID</c>: <c>'en_US'</c> (en_US.py).</summary>
    public string LocaleId { get; } = "en_US";

    /// <summary>Gets <c>dateSep</c>.</summary>
    public IReadOnlyList<string> DateSep { get; } = ["/", "."];

    /// <summary>Gets <c>timeSep</c>.</summary>
    public IReadOnlyList<string> TimeSep { get; } = [":"];

    /// <summary>Gets <c>meridian</c>.</summary>
    public IReadOnlyList<string> Meridian { get; } = ["AM", "PM"];

    /// <summary>Gets a value indicating whether the locale uses a meridian, <c>usesMeridian</c>.</summary>
    public bool UsesMeridian { get; } = true;

    /// <summary>Gets a value indicating whether the locale uses a 24-hour clock: en_US.py's <c>uses24 = False</c>.</summary>
    public bool Uses24 { get; }

    /// <summary>Gets <c>WeekdayOffsets</c>, empty until <c>Constants.__init__</c>'s <c>_buildOffsets</c> fills it.</summary>
    public OrderedDictionary<string, int> WeekdayOffsets { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets <c>MonthOffsets</c>, empty until <c>Constants.__init__</c>'s <c>_buildOffsets</c> fills it.</summary>
    public OrderedDictionary<string, int> MonthOffsets { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets <c>Weekdays</c>.</summary>
    public IReadOnlyList<string> Weekdays { get; } =
        ["monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday"];

    /// <summary>Gets <c>shortWeekdays</c>; <c>'tues|tue'</c> names two spellings of one day.</summary>
    public IReadOnlyList<string> ShortWeekdays { get; } = ["mon", "tues|tue", "wed", "thu", "fri", "sat", "sun"];

    /// <summary>Gets <c>Months</c>.</summary>
    public IReadOnlyList<string> Months { get; } =
    [
        "january", "february", "march", "april", "may", "june", "july",
        "august", "september", "october", "november", "december",
    ];

    /// <summary>Gets <c>shortMonths</c>.</summary>
    public IReadOnlyList<string> ShortMonths { get; } =
        ["jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec"];

    /// <summary>Gets <c>dateFormats</c>.</summary>
    public OrderedDictionary<string, string> DateFormats { get; } = new(StringComparer.Ordinal)
    {
        ["full"] = "EEEE, MMMM d, yyyy",
        ["long"] = "MMMM d, yyyy",
        ["medium"] = "MMM d, yyyy",
        ["short"] = "M/d/yy",
    };

    /// <summary>Gets <c>timeFormats</c>.</summary>
    public OrderedDictionary<string, string> TimeFormats { get; } = new(StringComparer.Ordinal)
    {
        ["full"] = "h:mm:ss a z",
        ["long"] = "h:mm:ss a z",
        ["medium"] = "h:mm:ss a",
        ["short"] = "h:mm a",
    };

    /// <summary>Gets <c>dp_order</c>.</summary>
    public IReadOnlyList<string> DpOrder { get; } = ["m", "d", "y"];

    /// <summary>Gets <c>numbers</c>; as in base.py it has no <c>'twelve'</c>.</summary>
    public OrderedDictionary<string, int> Numbers { get; } = new(StringComparer.Ordinal)
    {
        ["zero"] = 0,
        ["one"] = 1,
        ["a"] = 1,
        ["an"] = 1,
        ["two"] = 2,
        ["three"] = 3,
        ["four"] = 4,
        ["five"] = 5,
        ["six"] = 6,
        ["seven"] = 7,
        ["eight"] = 8,
        ["nine"] = 9,
        ["ten"] = 10,
        ["eleven"] = 11,
        ["thirteen"] = 13,
        ["fourteen"] = 14,
        ["fifteen"] = 15,
        ["sixteen"] = 16,
        ["seventeen"] = 17,
        ["eighteen"] = 18,
        ["nineteen"] = 19,
        ["twenty"] = 20,
    };

    /// <summary>Gets <c>decimal_mark</c>.</summary>
    public string DecimalMark { get; } = ".";

    /// <summary>Gets <c>units</c>: each unit's spellings.</summary>
    public OrderedDictionary<string, IReadOnlyList<string>> Units { get; } = new(StringComparer.Ordinal)
    {
        ["seconds"] = ["second", "seconds", "sec", "secs", "s"],
        ["minutes"] = ["minute", "minutes", "min", "mins", "m"],
        ["hours"] = ["hour", "hours", "hr", "h"],
        ["days"] = ["day", "days", "dy", "d"],
        ["weeks"] = ["week", "weeks", "wk", "w"],
        ["months"] = ["month", "months", "mth"],
        ["years"] = ["year", "years", "yr", "y"],
    };

    /// <summary>
    /// Gets <c>re_values</c>'s string entries, which <c>Constants.__init__</c> extends; its one list
    /// entry, <c>'now'</c>, is <see cref="ReValuesNow"/>.
    /// </summary>
    public OrderedDictionary<string, string> ReValues { get; } = new(StringComparer.Ordinal)
    {
        ["specials"] = "in|on|of|at",
        ["timeseparator"] = ":",
        ["rangeseparator"] = "-",
        ["daysuffix"] = "rd|st|nd|th",
        ["meridian"] = @"am|pm|a\.m\.|p\.m\.|a|p",
        ["qunits"] = "h|m|s|d|w|y",
    };

    /// <summary>Gets <c>re_values['now']</c>.</summary>
    public IReadOnlyList<string> ReValuesNow { get; } = ["now", "right now"];

    /// <summary>Gets <c>Modifiers</c>.</summary>
    public OrderedDictionary<string, int> Modifiers { get; } = new(StringComparer.Ordinal)
    {
        ["from"] = 1,
        ["before"] = -1,
        ["after"] = 1,
        ["ago"] = -1,
        ["prior"] = -1,
        ["prev"] = -1,
        ["last"] = -1,
        ["next"] = 1,
        ["previous"] = -1,
        ["end of"] = 0,
        ["this"] = 0,
        ["eod"] = 1,
        ["eom"] = 1,
        ["eoy"] = 1,
    };

    /// <summary>Gets <c>dayOffsets</c>.</summary>
    public OrderedDictionary<string, int> DayOffsets { get; } = new(StringComparer.Ordinal)
    {
        ["tomorrow"] = 1,
        ["today"] = 0,
        ["yesterday"] = -1,
    };

    /// <summary>Gets <c>re_sources</c>: the time of day each word stands for, as <c>hr</c>, <c>mn</c> and <c>sec</c>.</summary>
    public OrderedDictionary<string, IReadOnlyDictionary<string, int>> ReSources { get; } = new(StringComparer.Ordinal)
    {
        ["noon"] = HourOfDay(12),
        ["afternoon"] = HourOfDay(13),
        ["lunch"] = HourOfDay(12),
        ["morning"] = HourOfDay(6),
        ["breakfast"] = HourOfDay(8),
        ["dinner"] = HourOfDay(19),
        ["evening"] = HourOfDay(18),
        ["midnight"] = HourOfDay(0),
        ["night"] = HourOfDay(21),
        ["tonight"] = HourOfDay(21),
        ["eod"] = HourOfDay(17),
    };

    /// <summary>Gets <c>small</c>.</summary>
    public OrderedDictionary<string, int> Small { get; } = new(StringComparer.Ordinal)
    {
        ["zero"] = 0,
        ["one"] = 1,
        ["a"] = 1,
        ["an"] = 1,
        ["two"] = 2,
        ["three"] = 3,
        ["four"] = 4,
        ["five"] = 5,
        ["six"] = 6,
        ["seven"] = 7,
        ["eight"] = 8,
        ["nine"] = 9,
        ["ten"] = 10,
        ["eleven"] = 11,
        ["twelve"] = 12,
        ["thirteen"] = 13,
        ["fourteen"] = 14,
        ["fifteen"] = 15,
        ["sixteen"] = 16,
        ["seventeen"] = 17,
        ["eighteen"] = 18,
        ["nineteen"] = 19,
        ["twenty"] = 20,
        ["thirty"] = 30,
        ["forty"] = 40,
        ["fifty"] = 50,
        ["sixty"] = 60,
        ["seventy"] = 70,
        ["eighty"] = 80,
        ["ninety"] = 90,
    };

    /// <summary>Gets <c>magnitude</c>: thousand to decillion, as Python's unbounded <c>int</c>.</summary>
    public OrderedDictionary<string, BigInteger> Magnitude { get; } = new(StringComparer.Ordinal)
    {
        ["thousand"] = BigInteger.Pow(10, 3),
        ["million"] = BigInteger.Pow(10, 6),
        ["billion"] = BigInteger.Pow(10, 9),
        ["trillion"] = BigInteger.Pow(10, 12),
        ["quadrillion"] = BigInteger.Pow(10, 15),
        ["quintillion"] = BigInteger.Pow(10, 18),
        ["sextillion"] = BigInteger.Pow(10, 21),
        ["septillion"] = BigInteger.Pow(10, 24),
        ["octillion"] = BigInteger.Pow(10, 27),
        ["nonillion"] = BigInteger.Pow(10, 30),
        ["decillion"] = BigInteger.Pow(10, 33),
    };

    /// <summary>Gets <c>ignore</c>.</summary>
    public IReadOnlyList<string> Ignore { get; } = ["and", ","];

    /// <summary>One <c>re_sources</c> entry: <c>{'hr': hour, 'mn': 0, 'sec': 0}</c>.</summary>
    private static Dictionary<string, int> HourOfDay(int hour) =>
        new(StringComparer.Ordinal) { ["hr"] = hour, ["mn"] = 0, ["sec"] = 0 };
}
