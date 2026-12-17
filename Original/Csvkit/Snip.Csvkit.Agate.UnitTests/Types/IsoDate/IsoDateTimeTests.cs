using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.IsoDate;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Types.IsoDate;

/// <summary>
/// Pins isodate 0.7.2's <c>parse_datetime</c> (<c>isodatetime.py</c> lines 16-34) over the
/// <c>parse_date</c> and <c>parse_time</c> it calls. Each expected value is worked from the cited source.
/// </summary>
[TestClass]
public sealed class IsoDateTimeTests
{
    /// <summary>
    /// Basic and extended calendar, week and ordinal dates (<c>isodates.py</c> lines 51-81, 168-182)
    /// with basic and extended times and fractions (<c>isotime.py</c> lines 50-69, 105-144).
    /// </summary>
    /// <param name="text">The ISO 8601 date and time.</param>
    /// <param name="expected">The <c>isoformat()</c> of the result.</param>
    [TestMethod]
    [DataRow("2020-03-04T05:06:07", "2020-03-04T05:06:07")]
    [DataRow("20200304T050607", "2020-03-04T05:06:07")]
    [DataRow("2020-W10-3T05:06:07", "2020-03-04T05:06:07")]
    [DataRow("2021W011T05:06", "2021-01-04T05:06:00")]
    [DataRow("2020-064T05", "2020-03-04T05:00:00")]
    [DataRow("2020064T0506", "2020-03-04T05:06:00")]
    [DataRow("2020-03-04T05:06:07.5", "2020-03-04T05:06:07.500000")]
    [DataRow("2020-03-04T05:06:07,25", "2020-03-04T05:06:07.250000")]
    [DataRow("2020-03-04T050607.1234567", "2020-03-04T05:06:07.123456")]
    [DataRow("2020-03-04T05:06.5", "2020-03-04T05:06:30")]
    [DataRow("2020-03-04T0506,25", "2020-03-04T05:06:15")]
    [DataRow("2020-03-04T05.5", "2020-03-04T05:30:00")]
    [DataRow("2020-03-04T05,25", "2020-03-04T05:15:00")]
    public void ParseDateTime_DateAndTime_CombinesThem(string text, string expected)
    {
        PythonDateTime result = IsoDateTime.ParseDateTime(text);

        Assert.AreEqual(expected, result.IsoFormat());
        Assert.IsNull(result.UtcOffset);
    }

    /// <summary>
    /// <c>Z</c> gives isodate's <c>UTC</c> and a sign gives <c>FixedOffset</c> (<c>isotzinfo.py</c> lines
    /// 12-14, 28-33), with or without the colon and the minutes.
    /// </summary>
    /// <param name="text">The ISO 8601 date and time.</param>
    /// <param name="expected">The <c>isoformat()</c> of the result.</param>
    [TestMethod]
    [DataRow("2020-03-04T05:06:07Z", "2020-03-04T05:06:07+00:00")]
    [DataRow("2020-03-04T05:06:07+05:30", "2020-03-04T05:06:07+05:30")]
    [DataRow("2020-03-04T05:06:07-0800", "2020-03-04T05:06:07-08:00")]
    [DataRow("2020-03-04T05:06:07+05", "2020-03-04T05:06:07+05:00")]
    [DataRow("20200304T050607-03:30", "2020-03-04T05:06:07-03:30")]
    [DataRow("2020-03-04T05:06:07.25+05:99", "2020-03-04T05:06:07.250000+06:39")]
    public void ParseDateTime_ZoneDesignator_GivesTheOffset(string text, string expected)
    {
        Assert.AreEqual(expected, IsoDateTime.ParseDateTime(text).IsoFormat());
    }

    /// <summary><c>isodatetime.py</c> lines 25-31: <c>split("T")</c> must give exactly two parts.</summary>
    /// <param name="text">The text without exactly one upper-case <c>T</c>.</param>
    /// <param name="message">isodate's message, with Python's <c>%r</c> of the text.</param>
    [TestMethod]
    [DataRow("2020-03-04 05:06:07", "ISO 8601 time designator 'T' missing. Unable to parse datetime string '2020-03-04 05:06:07'")]
    [DataRow("2020-03-04t05:06:07", "ISO 8601 time designator 'T' missing. Unable to parse datetime string '2020-03-04t05:06:07'")]
    [DataRow("2020-03-04TT05:06:07", "ISO 8601 time designator 'T' missing. Unable to parse datetime string '2020-03-04TT05:06:07'")]
    [DataRow("it's", "ISO 8601 time designator 'T' missing. Unable to parse datetime string \"it's\"")]
    public void ParseDateTime_WithoutOneT_RaisesIso8601Error(string text, string message)
    {
        Iso8601Error error = Assert.ThrowsExactly<Iso8601Error>(() => IsoDateTime.ParseDateTime(text));

        Assert.AreEqual(message, error.Message);
        Assert.AreEqual("isodate.isoerror.ISO8601Error", error.TypeName);
    }

    /// <summary>
    /// An invalid part: no date pattern (<c>isodates.py</c> line 193), no time pattern (<c>isotime.py</c>
    /// line 145), or a part <c>date()</c> or <c>time()</c> refuses (CPython 3.14
    /// <c>_datetimemodule.c</c> lines 650-690). The date is parsed first, so its error wins.
    /// </summary>
    /// <param name="text">The ISO 8601 date and time.</param>
    /// <param name="typeName">The Python exception type.</param>
    /// <param name="message">Its message.</param>
    [TestMethod]
    [DataRow("2020-3-4T05:06", "isodate.isoerror.ISO8601Error", "Unrecognised ISO 8601 date format: '2020-3-4'")]
    [DataRow("2020-03-04T05:0", "isodate.isoerror.ISO8601Error", "Unrecognised ISO 8601 time format: '05:0'")]
    [DataRow("2020-03-04T", "isodate.isoerror.ISO8601Error", "Unrecognised ISO 8601 time format: ''")]
    [DataRow("2020-13-04Tbad", "ValueError", "month must be in 1..12, not 13")]
    [DataRow("2021-02-29T05:06", "ValueError", "day 29 must be in range 1..28 for month 2 in year 2021")]
    [DataRow("2020-03-04T24:00", "ValueError", "hour must be in 0..23, not 24")]
    [DataRow("2020-03-04T05:60", "ValueError", "minute must be in 0..59, not 60")]
    [DataRow("2020-03-04T05:06:60", "ValueError", "second must be in 0..59, not 60")]
    public void ParseDateTime_InvalidPart_Raises(string text, string typeName, string message)
    {
        PythonException error = Assert.Throws<PythonException>(() => IsoDateTime.ParseDateTime(text));

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    /// <summary>
    /// isodate's <c>FixedOffset</c> takes any two-digit hour, but Python's <c>call_utcoffset</c>
    /// (<c>_datetimemodule.c</c> lines 1516-1525) refuses an offset of a day or more on first use.
    /// </summary>
    /// <param name="text">The ISO 8601 date and time.</param>
    /// <param name="repr">The <c>repr()</c> of the offset's <c>timedelta</c>.</param>
    [TestMethod]
    [DataRow("2020-03-04T05:06+24:00", "datetime.timedelta(days=1)")]
    [DataRow("2020-03-04T05:06-25:30", "datetime.timedelta(days=-2, seconds=81000)")]
    [DataRow("2020-03-04T05:06-24", "datetime.timedelta(days=-1)")]
    public void ParseDateTime_OffsetOfADayOrMore_RaisesValueError(string text, string repr)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => IsoDateTime.ParseDateTime(text));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("offset must be a timedelta strictly between -timedelta(hours=24) and timedelta(hours=24), not " + repr, error.Message);
    }
}
