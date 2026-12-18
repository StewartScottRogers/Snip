using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.Inference;

/// <summary>
/// Pins agate 1.14.2's <c>DateTime.__init__</c> and <c>DateTime.cast</c> (<c>agate/data_types/date_time.py</c>,
/// lines 24-118) over the ported <c>Calendar.nlp</c>, <c>parseDT</c>, <c>strptime</c> and
/// <c>isodate.parse_datetime</c>. The clock reads 1 July 2024 12:00 local time, so the source time is
/// 2024-07-01 00:00.
/// </summary>
[TestClass]
public sealed class AgateDateTimeTests
{
    private static readonly PythonStructTimeTests.FixedTimeProvider Clock = new(new DateTimeOffset(2024, 7, 1, 10, 0, 0, TimeSpan.Zero));

    /// <summary>Lines 31-34: <c>_source_time</c> is today's local date at midnight.</summary>
    [TestMethod]
    public void SourceTime_IsTodayAtMidnight()
    {
        Assert.AreEqual(new DateTime(2024, 7, 1), new AgateDateTime(timeProvider: Clock).SourceTime);
    }

    /// <summary>
    /// Lines 95-109: one <c>nlp</c> match spanning the whole stripped text gives <c>parseDT</c>'s value when
    /// it has a date and a time (line 106), and the date at midnight when it has only a date (line 108).
    /// </summary>
    [TestMethod]
    [DataRow("2015-01-01 12:30", "2015-01-01 12:30:00")]
    [DataRow(" 1/2/2015 3pm ", "2015-01-02 15:00:00")]
    [DataRow("2015-01-01", "2015-01-01 00:00:00")]
    [DataRow("tomorrow", "2024-07-02 00:00:00")]
    public void Cast_WholeTextMatchWithDate_GivesTheDateTime(string value, string expected)
    {
        object? cast = new AgateDateTime(timeProvider: Clock).Cast(value);

        Assert.AreEqual(expected, cast!.ToString());
    }

    /// <summary>Lines 69-75: None, and a stripped value whose lower case is a default null value, are None.</summary>
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" na ")]
    [DataRow("N/A")]
    [DataRow("none")]
    [DataRow("Null")]
    [DataRow(".")]
    public void Cast_NullValue_IsNone(string? value)
    {
        Assert.IsNull(new AgateDateTime(timeProvider: Clock).Cast(value));
    }

    /// <summary>
    /// Lines 111-114: what <c>nlp</c> does not take falls back to <c>isodate.parse_datetime</c>, which keeps
    /// a zone designator.
    /// </summary>
    [TestMethod]
    public void Cast_IsoDateTimeWithOffset_FallsBackToIsodate()
    {
        object? cast = new AgateDateTime(timeProvider: Clock).Cast("2015-01-01T12:30:45+02:00");

        Assert.AreEqual("2015-01-01T12:30:45+02:00", ((PythonDateTime)cast!).IsoFormat());
    }

    /// <summary>
    /// Lines 106-118: a time alone, no match, two matches and a partial match all fail <c>nlp</c> and then
    /// <c>isodate</c>: <c>Can not parse value "%s" as datetime.</c>
    /// </summary>
    [TestMethod]
    [DataRow("3pm")]
    [DataRow("hello")]
    [DataRow("2015-01-01 and 2016-02-03")]
    [DataRow("Due 2015-01-01")]
    public void Cast_NotADateTime_CanNotParseAsDateTime(string value)
    {
        AgateCastException error = Assert.ThrowsExactly<AgateCastException>(() => new AgateDateTime(timeProvider: Clock).Cast(value));

        Assert.AreEqual($"Can not parse value \"{value}\" as datetime.", error.Message);
    }

    /// <summary>
    /// Lines 96-97: on 1 January of year 1, <c>yesterday</c> raises <c>OverflowError</c> inside <c>nlp</c>,
    /// which <c>except Exception</c> catches, leaving <c>isodate</c>, which refuses it too.
    /// </summary>
    [TestMethod]
    public void Cast_NlpRaises_FallsBackToIsodate()
    {
        AgateDateTime dateTime = new(timeProvider: new PythonStructTimeTests.FixedTimeProvider(new DateTimeOffset(1, 1, 1, 12, 0, 0, TimeSpan.Zero)));

        AgateCastException error = Assert.ThrowsExactly<AgateCastException>(() => dateTime.Cast("yesterday"));

        Assert.AreEqual(new DateTime(1, 1, 1), dateTime.SourceTime);
        Assert.AreEqual("Can not parse value \"yesterday\" as datetime.", error.Message);
    }

    /// <summary>Lines 79-93: with <c>datetime_format</c>, <c>datetime.strptime(d, datetime_format)</c>.</summary>
    [TestMethod]
    [DataRow("%Y%m%d%H%M", "201501011230", "2015-01-01 12:30:00")]
    [DataRow("%d/%m/%Y", "31/12/2015", "2015-12-31 00:00:00")]
    public void Cast_DatetimeFormat_ReadsWithStrptime(string datetimeFormat, string value, string expected)
    {
        AgateDateTime dateTime = new(datetimeFormat, timeProvider: Clock);

        object? cast = dateTime.Cast(value);

        Assert.AreEqual(expected, cast!.ToString());
        Assert.AreEqual(datetimeFormat, dateTime.DatetimeFormat);
    }

    /// <summary>Lines 87-88: <c>strptime</c>'s <c>ValueError</c> is <c>Value "%s" does not match date format.</c></summary>
    [TestMethod]
    public void Cast_DatetimeFormatMismatch_DoesNotMatchDateFormat()
    {
        AgateCastException error = Assert.ThrowsExactly<AgateCastException>(() => new AgateDateTime("%Y%m%d%H%M", timeProvider: Clock).Cast("2015-01-01"));

        Assert.AreEqual("Value \"2015-01-01\" does not match date format.", error.Message);
    }

    /// <summary>Line 30: the null values given replace the defaults.</summary>
    [TestMethod]
    public void Cast_GivenNullValues_ReplaceTheDefaults()
    {
        AgateDateTime dateTime = new(nullValues: ["-"], timeProvider: Clock);

        Assert.IsNull(dateTime.Cast("-"));
        Assert.ThrowsExactly<AgateCastException>(() => dateTime.Cast("NA"));
    }

    /// <summary>Line 30: without a clock the system clock is used.</summary>
    [TestMethod]
    public void SourceTime_SystemClock_IsMidnight()
    {
        Assert.AreEqual(TimeSpan.Zero, new AgateDateTime().SourceTime.TimeOfDay);
    }
}
