using System.Numerics;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Calendar;

/// <summary>
/// Pins parsedatetime 2.6's feedparser helpers (<c>__init__.py</c> lines 74-245) and CPython 3.14's
/// <c>email.utils.parsedate_tz</c> (<c>Lib/email/_parseaddr.py</c>), each expectation worked from the cited lines.
/// </summary>
[TestClass]
public sealed class FeedparserDatesTests
{
    private static readonly PythonStructTimeTests.FixedTimeProvider Clock = new(new DateTimeOffset(2024, 7, 1, 10, 0, 0, TimeSpan.Zero));

    /// <summary>Lines 182-186 with <c>_extract_date</c> and <c>_extract_time</c>: a whole W3C-DTF date-time, its tail <c>(0, 0, 0)</c>.</summary>
    [TestMethod]
    [DataRow("2024-01-15T10:20:30Z", 2024, 1, 15, 10, 20, 30)]
    [DataRow("2024-01-15T10:20:30,5+01:00", 2024, 1, 15, 10, 20, 30)]
    [DataRow("2024-01-15T102030.25-0500", 2024, 1, 15, 10, 20, 30)]
    [DataRow("2024-01-15T1020Z", 2024, 1, 15, 10, 20, 0)]
    [DataRow("2024-01-15", 2024, 1, 15, 0, 0, 0)]
    [DataRow("2024-03", 2024, 3, 1, 0, 0, 0)]
    [DataRow("2024", 2024, 1, 1, 0, 0, 0)]
    [DataRow("0050-01-02", 2050, 1, 2, 0, 0, 0)]
    [DataRow("0999-01-02", 0, 0, 0, 0, 0, 0)]
    public void ParseDateW3dtf_WholeMatch_ReturnsTuple(string text, int year, int month, int day, int hour, int minute, int second)
    {
        Assert.AreEqual(new PythonStructTime(year, month, day, hour, minute, second, 0, 0, 0), FeedparserDates.ParseDateW3dtf(text, Clock));
    }

    /// <summary>Line 184: <c>m is None or m.group() != dateString</c> gives <c>None</c>; the time needs its zone (<c>__tzd_re</c> is not optional).</summary>
    [TestMethod]
    [DataRow("2024-01-15T10:20:30")]
    [DataRow("x2024")]
    [DataRow("2024-01-15 ")]
    [DataRow("20240115T102030Z")]
    public void ParseDateW3dtf_NotWholeMatch_ReturnsNull(string text)
    {
        Assert.IsNull(FeedparserDates.ParseDateW3dtf(text, Clock));
    }

    /// <summary>Lines 84-88: a Julian day makes the month the float <c>julian / 30 + 1</c>, which <c>time.mktime</c> refuses.</summary>
    [TestMethod]
    [DataRow("2024-015")]
    [DataRow("2024015")]
    public void ParseDateW3dtf_JulianDay_RaisesTypeError(string text)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => FeedparserDates.ParseDateW3dtf(text, Clock));

        Assert.AreEqual("TypeError", error.TypeName);
        Assert.AreEqual("'float' object cannot be interpreted as an integer", error.Message);
    }

    /// <summary>Lines 122-123: <c>_extract_time(None)</c> is <c>(0, 0, 0)</c>.</summary>
    [TestMethod]
    public void ExtractTime_None_ReturnsZeros()
    {
        Assert.AreEqual((0, 0, 0), FeedparserDates.ExtractTime(null));
    }

    /// <summary>Lines 138-146 <c>_pop_time_accuracy</c>: each of <c>hours</c>, <c>minutes</c> and <c>seconds</c> that matched text adds its accuracy.</summary>
    [TestMethod]
    [DataRow("10:20:30", 32 | 64 | 128)]
    [DataRow("10::30", 32 | 128)]
    [DataRow(":20:", 64)]
    [DataRow("::", 0)]
    public void PopTimeAccuracy_MatchedGroups_UpdateContext(string text, int accuracy)
    {
        Match match = Regex.Match(text, @"(?<hours>\d+)?:(?<minutes>\d*):(?<seconds>\d+)?");
        ParseDateTimeContext context = new();

        FeedparserDates.PopTimeAccuracy(match, context);

        Assert.AreEqual(accuracy, context.Accuracy);
    }

    /// <summary>Lines 139-140: <c>_pop_time_accuracy(None, ctx)</c> leaves the context alone.</summary>
    [TestMethod]
    public void PopTimeAccuracy_None_LeavesContext()
    {
        ParseDateTimeContext context = new();

        FeedparserDates.PopTimeAccuracy(null, context);

        Assert.AreEqual(0, context.Accuracy);
    }

    /// <summary>
    /// Lines 226-242 <c>_parse_date_rfc822</c>: drops a day name, turns <c>time+zone</c> into <c>time zone</c>, and pads a
    /// short date with <c>' 00:00:00 GMT'</c> before <c>parsedate_tz</c>.
    /// </summary>
    [TestMethod]
    [DataRow("Mon, 15 Jan 2024 10:20:30 +0100", 2024, 1, 15, 10, 20, 30, 3600)]
    [DataRow("mon 15 Jan 2024 10:20:30 GMT", 2024, 1, 15, 10, 20, 30, 0)]
    [DataRow("15 Jan 2024 10:20:30+0100", 2024, 1, 15, 10, 20, 30, 3600)]
    [DataRow("15 Jan 2024 10:20", 2024, 1, 15, 10, 20, 0, 0)]
    [DataRow("15 Jan 2024", 2024, 1, 15, 0, 0, 0, 0)]
    public void ParseDateRfc822_Dates_ReturnParsedateTz(string text, int year, int month, int day, int hour, int minute, int second, int offset)
    {
        AssertParsed(FeedparserDates.ParseDateRfc822(text), year, month, day, hour, minute, second, offset);
    }

    /// <summary>Line 230: <c>'Mon.'</c> is dropped here, but <c>parsedate_tz</c> reads the original text and finds no month.</summary>
    [TestMethod]
    [DataRow("Mon. 15 Jan 2024 10:20:30 GMT")]
    [DataRow("hello")]
    [DataRow("2024-01-15T10:20:30Z")]
    public void ParseDateRfc822_NoDate_ReturnsNull(string text)
    {
        Assert.IsNull(FeedparserDates.ParseDateRfc822(text));
    }

    /// <summary>Line 230: <c>data[0]</c> of an empty split raises <c>IndexError</c>.</summary>
    [TestMethod]
    public void ParseDateRfc822_Empty_RaisesIndexError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => FeedparserDates.ParseDateRfc822(string.Empty));

        Assert.AreEqual("IndexError", error.TypeName);
        Assert.AreEqual("list index out of range", error.Message);
    }

    /// <summary><c>_parsedate_tz</c>: the day name, comma, RFC 850, zone split, month swap, comma and clock forms it reads.</summary>
    [TestMethod]
    [DataRow("Monday,15 Jan 2024 10:20:30 GMT", 2024, 1, 15, 10, 20, 30, 0)]
    [DataRow("15-Jan-24 10:20:30 GMT", 2024, 1, 15, 10, 20, 30, 0)]
    [DataRow("15 Jan 2024 10:20:30-0500", 2024, 1, 15, 10, 20, 30, -18000)]
    [DataRow("Jan 15 2024 10:20:30 EST", 2024, 1, 15, 10, 20, 30, -18000)]
    [DataRow("Jan 15, 2024 10:20:30 pdt", 2024, 1, 15, 10, 20, 30, -25200)]
    [DataRow("15 September 2024 10:20:30 GMT", 2024, 9, 15, 10, 20, 30, 0)]
    [DataRow("15 may 2024 10:20:30 GMT", 2024, 5, 15, 10, 20, 30, 0)]
    [DataRow("15 Jan 10:20:30 2024 GMT", 2024, 1, 15, 10, 20, 30, 0)]
    [DataRow("15 Jan 2024, 10:20:30, GMT", 2024, 1, 15, 10, 20, 30, 0)]
    [DataRow("15 Jan GMT 10:20:30 2024", 2024, 1, 15, 10, 20, 30, 0)]
    [DataRow("15 Jan 2024 10.20 GMT", 2024, 1, 15, 10, 20, 0, 0)]
    [DataRow("15 Jan 2024 10.20.30 GMT", 2024, 1, 15, 10, 20, 30, 0)]
    [DataRow("15 Jan 99 10:20:30 GMT", 1999, 1, 15, 10, 20, 30, 0)]
    [DataRow("15 Jan 68 10:20:30 GMT", 2068, 1, 15, 10, 20, 30, 0)]
    [DataRow("15 Jan 2024 10:20:30 -0000", 2024, 1, 15, 10, 20, 30, 0)]
    [DataRow("15 Jan 2024 10:20:30 +0000", 2024, 1, 15, 10, 20, 30, 0)]
    [DataRow("15 Jan 2024 10:20:30 +0130", 2024, 1, 15, 10, 20, 30, 5400)]
    [DataRow("15 Jan 2024 10:20:30 +\u0661\u0660\u0660", 2024, 1, 15, 10, 20, 30, 3600)]
    [DataRow("15 Jan 2024 10:20:30 xyz", 2024, 1, 15, 10, 20, 30, 0)]
    [DataRow("15 Jan 1_999 1_0:20:30 GMT", 1999, 1, 15, 10, 20, 30, 0)]
    public void ParseDateTz_Dates_ReturnTuple(string text, int year, int month, int day, int hour, int minute, int second, int offset)
    {
        AssertParsed(FeedparserDates.ParseDateTz(text), year, month, day, hour, minute, second, offset);
    }

    /// <summary><c>_parsedate_tz</c>'s <c>return None</c> paths, and the <c>ValueError</c> of each <c>int()</c>.</summary>
    [TestMethod]
    [DataRow("")]
    [DataRow(" \u001C ")]
    [DataRow("Mon")]
    [DataRow("15-Jan 10:20:30 GMT")]
    [DataRow("-Jan-2024 10:20 GMT")]
    [DataRow("15 16 2024 10:20 GMT")]
    [DataRow("15 Jan , 10:20:30 GMT")]
    [DataRow("15 Jan 2024 1020 GMT")]
    [DataRow("15 Jan 2024 1:2:3:4 GMT")]
    [DataRow("15 Jan 2024 10.20.30.40 GMT")]
    [DataRow("15 Jan 2024 10:2x:30 GMT")]
    [DataRow("15x Jan 2024 10:20:30 GMT")]
    [DataRow("15 Jan 2024 x:20:30 GMT")]
    [DataRow("15 Jan 2024 10:20:x GMT")]
    [DataRow("15 Jan \u00B2024 10:20:30 2024")]
    public void ParseDateTz_NoDate_ReturnsNull(string text)
    {
        Assert.IsNull(FeedparserDates.ParseDateTz(text));
    }

    /// <summary>A field past a C int raises the <c>OverflowError</c> of CPython's <c>"i"</c> converter (ADR-0093).</summary>
    [TestMethod]
    [DataRow("15 Jan 99999999999 10:20:30 GMT", "signed integer is greater than maximum")]
    [DataRow("-99999999999 Jan 2024 10:20:30 GMT", "signed integer is less than minimum")]
    [DataRow("15 Jan 2024 100000000000000000000:20:30 GMT", "Python int too large to convert to C long")]
    [DataRow("15 Jan 2024 10:20:-100000000000000000000 GMT", "Python int too large to convert to C long")]
    public void ParseDateTz_FieldPastCInt_RaisesOverflowError(string text, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => FeedparserDates.ParseDateTz(text));

        Assert.AreEqual("OverflowError", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    /// <summary><c>int(str)</c>: a sign, Unicode decimal digits (also past the BMP) and single underscores between digits.</summary>
    [TestMethod]
    [DataRow("1_000", 1000)]
    [DataRow("+5", 5)]
    [DataRow("-5", -5)]
    [DataRow("\u0663", 3)]
    [DataRow("\U0001D7D9\U0001D7D8", 10)]
    public void ParsePythonInt_Valid_ReturnsValue(string text, int value)
    {
        Assert.AreEqual(new BigInteger(value), FeedparserDates.ParsePythonInt(text));
    }

    /// <summary><c>int(str)</c> raises <c>ValueError</c> for these.</summary>
    [TestMethod]
    [DataRow("")]
    [DataRow("+")]
    [DataRow("-")]
    [DataRow("_1")]
    [DataRow("1_")]
    [DataRow("1__0")]
    [DataRow("+-1")]
    [DataRow("\u00B2")]
    public void ParsePythonInt_Invalid_ReturnsNull(string text)
    {
        Assert.IsNull(FeedparserDates.ParsePythonInt(text));
    }

    /// <summary><c>int(str)</c> raises <c>ValueError</c> past <c>sys.get_int_max_str_digits()</c>, 4,300 digits.</summary>
    [TestMethod]
    public void ParsePythonInt_PastDigitLimit_ReturnsNull()
    {
        Assert.IsNotNull(FeedparserDates.ParsePythonInt(new string('1', 4300)));
        Assert.IsNull(FeedparserDates.ParsePythonInt(new string('1', 4301)));
    }

    private static void AssertParsed((PythonStructTime Time, BigInteger TimeZoneOffset)? parsed, int year, int month, int day, int hour, int minute, int second, int offset)
    {
        Assert.IsNotNull(parsed);
        Assert.AreEqual(new PythonStructTime(year, month, day, hour, minute, second, 0, 1, -1), parsed.Value.Time);
        Assert.AreEqual(new BigInteger(offset), parsed.Value.TimeZoneOffset);
    }
}
