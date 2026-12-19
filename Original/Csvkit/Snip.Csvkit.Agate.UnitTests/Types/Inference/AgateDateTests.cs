using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.Inference;

/// <summary>
/// Pins agate 1.14.2's <c>Date.cast</c> (<c>agate/data_types/date.py</c>, lines 52-96) over the ported
/// <c>Calendar.nlp</c> and <c>strptime</c>. The source time is <c>ZERO_DT</c>, 0001-01-01 00:00 (line 9).
/// </summary>
[TestClass]
public sealed class AgateDateTests
{
    private static readonly PythonStructTimeTests.FixedTimeProvider Clock = new(new DateTimeOffset(2024, 7, 1, 10, 0, 0, TimeSpan.Zero));

    /// <summary>Line 9: <c>ZERO_DT = datetime.combine(date.min, time.min)</c>.</summary>
    [TestMethod]
    public void ZeroDT_IsTheFirstMomentOfYearOne()
    {
        Assert.AreEqual(new DateTime(1, 1, 1, 0, 0, 0), AgateDate.ZeroDT);
    }

    /// <summary>
    /// Lines 88-94: one <c>nlp</c> match spanning the whole stripped text (line 65) with a date and no
    /// time gives <c>value.date()</c>; <c>tomorrow</c> is the day after <c>ZERO_DT</c>.
    /// </summary>
    [TestMethod]
    [DataRow("2015-01-01", "2015-01-01")]
    [DataRow(" 1/2/2015 ", "2015-01-02")]
    [DataRow("Jan 1 2015", "2015-01-01")]
    [DataRow("1 January 2015", "2015-01-01")]
    [DataRow("tomorrow", "0001-01-02")]
    public void Cast_WholeTextDate_GivesTheDate(string value, string expected)
    {
        object? cast = new AgateDate(timeProvider: Clock).Cast(value);

        Assert.AreEqual(expected, ((PythonDate)cast!).IsoFormat());
    }

    /// <summary>Lines 61-68: None, and a stripped value whose lower case is a default null value, are None.</summary>
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" NA ")]
    [DataRow("N/A")]
    [DataRow("None")]
    [DataRow("NULL")]
    [DataRow(".")]
    public void Cast_NullValue_IsNone(string? value)
    {
        Assert.IsNull(new AgateDate(timeProvider: Clock).Cast(value));
    }

    /// <summary>
    /// Lines 89-91: no match (None, a <c>TypeError</c> to unpack) and two matches (a <c>ValueError</c>) are
    /// <c>Value "%s" does not match date format.</c>
    /// </summary>
    [TestMethod]
    [DataRow("hello")]
    [DataRow("2015-01-01 and 2016-02-03")]
    public void Cast_NotOneMatch_DoesNotMatchDateFormat(string value)
    {
        AgateCastException error = Assert.ThrowsExactly<AgateCastException>(() => new AgateDate(timeProvider: Clock).Cast(value));

        Assert.AreEqual($"Value \"{value}\" does not match date format.", error.Message);
    }

    /// <summary>
    /// Lines 89-91: from <c>ZERO_DT</c>, <c>yesterday</c> raises <c>OverflowError</c> (<c>date value out of
    /// range</c>) and <c>last year</c> raises <c>ValueError</c> (year 0) inside <c>nlp</c>; lines 90-91 catch both.
    /// </summary>
    [TestMethod]
    [DataRow("yesterday")]
    [DataRow("last year")]
    public void Cast_ParseOutOfRange_DoesNotMatchDateFormat(string value)
    {
        AgateCastException error = Assert.ThrowsExactly<AgateCastException>(() => new AgateDate(timeProvider: Clock).Cast(value));

        Assert.AreEqual($"Value \"{value}\" does not match date format.", error.Message);
    }

    /// <summary>
    /// Line 93: <c>_evalUnits</c> catches the <c>OverflowError</c> of <c>3 days ago</c> from <c>ZERO_DT</c> and
    /// leaves the context empty, so the whole-text match has no date: <c>Can not parse value "%s" as date.</c>
    /// </summary>
    [TestMethod]
    public void Cast_UnitsBeforeYearOne_CanNotParseAsDate()
    {
        AgateCastException error = Assert.ThrowsExactly<AgateCastException>(() => new AgateDate(timeProvider: Clock).Cast("3 days ago"));

        Assert.AreEqual("Can not parse value \"3 days ago\" as date.", error.Message);
    }

    /// <summary>
    /// Lines 93 and 96: a match with a time, or one that is not the whole text, is
    /// <c>Can not parse value "%s" as date.</c>
    /// </summary>
    [TestMethod]
    [DataRow("2015-01-01 12:30")]
    [DataRow("3pm")]
    [DataRow("Due 2015-01-01")]
    public void Cast_TimeOrPartialMatch_CanNotParseAsDate(string value)
    {
        AgateCastException error = Assert.ThrowsExactly<AgateCastException>(() => new AgateDate(timeProvider: Clock).Cast(value));

        Assert.AreEqual($"Can not parse value \"{value}\" as date.", error.Message);
    }

    /// <summary>Lines 72-86: with <c>date_format</c>, <c>datetime.strptime(d, date_format).date()</c>.</summary>
    [TestMethod]
    [DataRow("%d/%m/%Y", "31/12/2015", "2015-12-31")]
    [DataRow("%Y%m%d", "20010101", "2001-01-01")]
    [DataRow("%Y-%m-%d %H:%M", "2015-01-01 12:30", "2015-01-01")]
    public void Cast_DateFormat_ReadsWithStrptime(string dateFormat, string value, string expected)
    {
        AgateDate date = new(dateFormat, timeProvider: Clock);

        object? cast = date.Cast(value);

        Assert.AreEqual(expected, ((PythonDate)cast!).IsoFormat());
        Assert.AreEqual(dateFormat, date.DateFormat);
    }

    /// <summary>Lines 80-81: <c>strptime</c>'s <c>ValueError</c> is <c>Value "%s" does not match date format.</c></summary>
    [TestMethod]
    public void Cast_DateFormatMismatch_DoesNotMatchDateFormat()
    {
        AgateCastException error = Assert.ThrowsExactly<AgateCastException>(() => new AgateDate("%d/%m/%Y", timeProvider: Clock).Cast("2015-12-31"));

        Assert.AreEqual("Value \"2015-12-31\" does not match date format.", error.Message);
    }

    /// <summary>Line 72: an empty <c>date_format</c> is falsy, so natural language is parsed.</summary>
    [TestMethod]
    public void Cast_EmptyDateFormat_ParsesNaturalLanguage()
    {
        object? cast = new AgateDate(string.Empty, timeProvider: Clock).Cast("2015-01-01");

        Assert.AreEqual("2015-01-01", ((PythonDate)cast!).IsoFormat());
    }

    /// <summary>Line 24: the null values given replace the defaults.</summary>
    [TestMethod]
    public void Cast_GivenNullValues_ReplaceTheDefaults()
    {
        AgateDate date = new(nullValues: ["-"], timeProvider: Clock);

        Assert.IsNull(date.Cast("-"));
        Assert.ThrowsExactly<AgateCastException>(() => date.Cast(string.Empty));
    }

    /// <summary>Line 29: without a clock the system clock is used; a date does not depend on it.</summary>
    [TestMethod]
    public void Cast_SystemClock_GivesTheDate()
    {
        Assert.AreEqual(new PythonDate(new DateOnly(2015, 1, 1)), new AgateDate().Cast("2015-01-01"));
    }
}
