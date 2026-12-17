using System.Numerics;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

/// <summary>Pins parsedatetime 2.6's <c>Constants(localeID=None)</c> without PyICU, over <c>pdt_locales/base.py</c> and <c>en_US.py</c>.</summary>
[TestClass]
public sealed class ParseDateTimeConstantsTests
{
    /// <summary>base.py lines 11-199 as en_US.py overrides them (<c>localeID = 'en_US'</c>, <c>uses24 = False</c>).</summary>
    [TestMethod]
    public void Locale_HoldsEnUsTables()
    {
        ParseDateTimeLocale locale = new ParseDateTimeConstants().Locale;

        Assert.AreEqual("en_US", locale.LocaleId);
        Assert.IsFalse(locale.Uses24);
        Assert.IsTrue(locale.UsesMeridian);
        CollectionAssert.AreEqual(new[] { "/", "." }, locale.DateSep.ToArray());
        CollectionAssert.AreEqual(new[] { ":" }, locale.TimeSep.ToArray());
        CollectionAssert.AreEqual(new[] { "AM", "PM" }, locale.Meridian.ToArray());
        CollectionAssert.AreEqual(new[] { "m", "d", "y" }, locale.DpOrder.ToArray());
        Assert.AreEqual("M/d/yy", locale.DateFormats["short"]);
        Assert.AreEqual("h:mm:ss a z", locale.TimeFormats["full"]);
        Assert.AreEqual(".", locale.DecimalMark);
        Assert.AreEqual(22, locale.Numbers.Count);
        Assert.IsFalse(locale.Numbers.ContainsKey("twelve"));
        Assert.AreEqual(12, locale.Small["twelve"]);
        Assert.AreEqual(90, locale.Small["ninety"]);
        Assert.AreEqual(BigInteger.Parse("1000000000000000000000000000000000"), locale.Magnitude["decillion"]);
        CollectionAssert.AreEqual(new[] { "month", "months", "mth" }, locale.Units["months"].ToArray());
        Assert.AreEqual(-1, locale.Modifiers["ago"]);
        Assert.AreEqual(0, locale.Modifiers["end of"]);
        Assert.AreEqual(-1, locale.DayOffsets["yesterday"]);
        Assert.AreEqual(19, locale.ReSources["dinner"]["hr"]);
        Assert.AreEqual(0, locale.ReSources["dinner"]["sec"]);
        CollectionAssert.AreEqual(new[] { "now", "right now" }, locale.ReValuesNow.ToArray());
        CollectionAssert.AreEqual(new[] { "and", "," }, locale.Ignore.ToArray());
        Assert.HasCount(25, ParseDateTimeLocale.LocaleKeys);
        Assert.Contains("re_values", ParseDateTimeLocale.LocaleKeys);
    }

    /// <summary>__init__.py lines 2282-2320: the locale falls back to en_US, PyICU is off, and the default settings.</summary>
    [TestMethod]
    public void Constructor_SetsDefaults()
    {
        ParseDateTimeConstants constants = new();

        Assert.AreEqual("en_US", constants.LocaleId);
        CollectionAssert.AreEqual(new[] { "en_US" }, constants.FallbackLocales.ToArray());
        Assert.IsFalse(constants.UsePyIcu);
        Assert.AreEqual(1, constants.Second);
        Assert.AreEqual(60, constants.Minute);
        Assert.AreEqual(3600, constants.Hour);
        Assert.AreEqual(86400, constants.Day);
        Assert.AreEqual(604800, constants.Week);
        Assert.AreEqual(2592000, constants.Month);
        Assert.AreEqual(31536000, constants.Year);
        Assert.AreEqual("-", constants.RangeSep);
        Assert.AreEqual(50, constants.BirthdayEpoch);
        Assert.IsFalse(constants.StartTimeFromSourceTime);
        Assert.AreEqual(9, constants.StartHour);
        Assert.AreEqual(1, constants.YearParseStyle);
        Assert.AreEqual(1, constants.DowParseStyle);
        Assert.IsFalse(constants.CurrentDowParseStyle);
        Assert.HasCount(49, constants.LeapYears);
        Assert.AreEqual(1904, constants.LeapYears[0]);
        Assert.AreEqual(2096, constants.LeapYears[^1]);
    }

    /// <summary>__init__.py line 2244 <c>_initSymbols</c>: <c>am</c> and <c>pm</c> with their initials, dotted and lower-case forms.</summary>
    [TestMethod]
    public void InitSymbols_BuildsAmAndPm()
    {
        ParseDateTimeConstants constants = new();

        CollectionAssert.AreEqual(new[] { "AM", "A", "A.M.", "am", "a", "a.m." }, constants.Am.ToArray());
        CollectionAssert.AreEqual(new[] { "PM", "P", "P.M.", "pm", "p", "p.m." }, constants.Pm.ToArray());
    }

    /// <summary>__init__.py lines 2420-2441: the joined alternations; units sorted longest first, stably; <c>re.escape</c> on each.</summary>
    [TestMethod]
    public void ReValues_HoldJoinedAlternations()
    {
        OrderedDictionary<string, string> reValues = new ParseDateTimeConstants().Locale.ReValues;

        Assert.AreEqual("january|february|march|april|may|june|july|august|september|october|november|december", reValues["months"]);
        Assert.AreEqual("jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec", reValues["shortmonths"]);
        Assert.AreEqual("monday|tuesday|wednesday|thursday|friday|saturday|sunday", reValues["days"]);
        Assert.AreEqual("mon|tues|tue|wed|thu|fri|sat|sun", reValues["shortdays"]);
        Assert.AreEqual("tomorrow|today|yesterday", reValues["dayoffsets"]);
        Assert.AreEqual(
            "zero|one|a|an|two|three|four|five|six|seven|eight|nine|ten|eleven|thirteen|fourteen|fifteen|sixteen|seventeen|eighteen|nineteen|twenty",
            reValues["numbers"]);
        Assert.AreEqual(@"\.", reValues["decimal_mark"]);
        Assert.AreEqual(
            "seconds|minutes|second|minute|months|hours|weeks|month|years|secs|mins|hour|days|week|year|sec|min|day|mth|hr|dy|wk|yr|s|m|h|d|w|y",
            reValues["units"]);
        Assert.AreEqual(@"from|before|after|ago|prior|prev|last|next|previous|end\ of|this|eod|eom|eoy", reValues["modifiers"]);
        Assert.AreEqual("noon|afternoon|lunch|morning|breakfast|dinner|evening|midnight|night|tonight|eod", reValues["sources"]);
        Assert.AreEqual(":|AM|PM", reValues["timecomponents"]);
        Assert.AreEqual(@"am|pm|a\.m\.|p\.m\.|a|p", reValues["meridian"]);
    }

    /// <summary>__init__.py lines 2456-2466 <c>_buildOffsets</c>: weekdays from 0, months from 1, each spelling of <c>'tues|tue'</c>.</summary>
    [TestMethod]
    public void BuildOffsets_FillsWeekdayAndMonthOffsets()
    {
        ParseDateTimeLocale locale = new ParseDateTimeConstants().Locale;

        Assert.AreEqual(0, locale.WeekdayOffsets["monday"]);
        Assert.AreEqual(6, locale.WeekdayOffsets["sunday"]);
        Assert.AreEqual(1, locale.WeekdayOffsets["tues"]);
        Assert.AreEqual(1, locale.WeekdayOffsets["tue"]);
        Assert.AreEqual(15, locale.WeekdayOffsets.Count);
        Assert.AreEqual(1, locale.MonthOffsets["january"]);
        Assert.AreEqual(5, locale.MonthOffsets["may"]);
        Assert.AreEqual(12, locale.MonthOffsets["dec"]);
        Assert.AreEqual(23, locale.MonthOffsets.Count);
    }

    /// <summary>__init__.py line 2740 <c>daysInMonth</c>: None outside 1 to 12; February's leap days from <c>_leapYears</c> or <c>calendar.isleap</c>.</summary>
    [TestMethod]
    [DataRow(0, 2024, null)]
    [DataRow(13, 2024, null)]
    [DataRow(4, 2024, 30)]
    [DataRow(2, 2024, 29)]
    [DataRow(2, 2023, 28)]
    [DataRow(2, 1900, 28)]
    [DataRow(2, 2000, 29)]
    [DataRow(2, 1600, 29)]
    [DataRow(2, 2100, 28)]
    public void DaysInMonth_CountsLeapFebruaries(int month, int year, int? expected)
    {
        Assert.AreEqual(expected, new ParseDateTimeConstants().DaysInMonth(month, year));
    }

    /// <summary><c>daysInMonth</c> appends a leap year outside <c>range(1904, 2097, 4)</c> to <c>_leapYears</c>.</summary>
    [TestMethod]
    public void DaysInMonth_NewLeapYear_IsRemembered()
    {
        ParseDateTimeConstants constants = new();

        Assert.AreEqual(29, constants.DaysInMonth(2, 2104));
        Assert.AreEqual(2104, constants.LeapYears[^1]);
        Assert.AreEqual(29, constants.DaysInMonth(2, 2104));
        Assert.HasCount(50, constants.LeapYears);
    }

    /// <summary>__init__.py line 2760 <c>getSource</c>: the word's <c>hr</c>, <c>mn</c> and <c>sec</c> over the source time; None for another word.</summary>
    [TestMethod]
    public void GetSource_KnownWord_OverridesTimeOfDay()
    {
        ParseDateTimeConstants constants = new();
        PythonStructTime source = new(2024, 3, 5, 7, 8, 9, 1, 65, 0);

        Assert.AreEqual(new PythonStructTime(2024, 3, 5, 12, 0, 0, 1, 65, 0), constants.GetSource("noon", source));
        Assert.IsNull(constants.GetSource("teatime", source));
    }

    /// <summary><c>getSource</c> with no source time reads <c>time.localtime()</c>.</summary>
    [TestMethod]
    public void GetSource_NoSourceTime_ReadsLocalTime()
    {
        ParseDateTimeConstants constants = new(new PythonStructTimeTests.FixedTimeProvider(new DateTimeOffset(2024, 12, 29, 10, 30, 0, TimeSpan.Zero)));

        Assert.AreEqual(new PythonStructTime(2024, 12, 29, 21, 0, 0, 6, 364, 0), constants.GetSource("night"));
    }

    /// <summary>__init__.py line 2730 <c>__getattr__</c>: a <c>CRE_*</c> name compiles once; another name raises <c>AttributeError</c>.</summary>
    [TestMethod]
    public void Compiled_CachesPatternsAndRejectsOtherNames()
    {
        ParseDateTimeConstants constants = new();

        Assert.AreSame(constants.Compiled("CRE_DATE"), constants.Compiled("CRE_DATE"));
        Assert.HasCount(30, constants.CreSource);
        PythonException exception = Assert.ThrowsExactly<PythonException>(() => constants.Compiled("CRE_NOPE"));
        Assert.AreEqual("AttributeError", exception.TypeName);
        Assert.AreEqual("CRE_NOPE", exception.Message);
    }

    /// <summary>
    /// BL-258: one instance's first uses of <c>Compiled</c>, the same and different names at once from
    /// many threads, each get the one cached pattern and never corrupt the cache.
    /// </summary>
    [TestMethod]
    public void Compiled_ConcurrentFirstUse_ReturnsOneCorrectPatternPerName()
    {
        ParseDateTimeConstants constants = new();
        string[] names = [.. constants.CreSource.Keys];
        const int Rounds = 64;
        Regex[] results = new Regex[names.Length * Rounds];
        int rejected = 0;

        Parallel.For(0, results.Length, index =>
        {
            results[index] = constants.Compiled(names[index % names.Length]);
            if (Assert.ThrowsExactly<PythonException>(() => constants.Compiled("CRE_NOPE")).TypeName == "AttributeError")
            {
                Interlocked.Increment(ref rejected);
            }
        });

        Assert.AreEqual(results.Length, rejected);
        ParseDateTimeConstants reference = new();
        for (int index = 0; index < results.Length; index++)
        {
            string name = names[index % names.Length];
            Assert.AreSame(constants.Compiled(name), results[index]);
            Assert.AreEqual(reference.Compiled(name).ToString(), results[index].ToString());
            Assert.AreEqual(ParseDateTimeConstants.ReOption, results[index].Options);
        }
    }
}
