namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on mlr 6.24.0.</summary>
[TestClass]
public sealed class GmtTimestampFunctionsTests
{
    [TestMethod]
    [DataRow("i:0", "1970-01-01T00:00:00Z")]
    [DataRow("i:1500000000", "2017-07-14T02:40:00Z")]
    [DataRow("f:1500000000.123456", "2017-07-14T02:40:00Z")]
    [DataRow("i:-1", "1969-12-31T23:59:59Z")]
    [DataRow("f:-1.5", "1969-12-31T23:59:58Z")]
    [DataRow("i:253402300800", "10000-01-01T00:00:00Z")]
    [DataRow("i:-62198755200", "-001-01-01T00:00:00Z")]
    [DataRow("s:abc", "abc")]
    [DataRow("empty", "")]
    [DataRow("absent", "(absent)")]
    [DataRow("true", "true")]
    [DataRow("map", "(map)")]
    public void SecondsToGmt_OneArgument_GivesMillersTimestamp(string seconds, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("sec2gmt", seconds);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("f:1500000000.123456", "i:3", "2017-07-14T02:40:00.123Z")]
    [DataRow("i:1500000000", "i:3", "2017-07-14T02:40:00.000Z")]
    [DataRow("f:1500000000.987654321", "i:9", "2017-07-14T02:40:00.987654209Z")]
    [DataRow("f:1500000000.5", "i:0", "2017-07-14T02:40:00Z")]
    [DataRow("f:1500000000.5", "i:-1", "2017-07-14T02:40:00Z")]
    [DataRow("i:1500000000", "i:12", "2017-07-14T02:40:00.000000000Z")]
    [DataRow("i:-62198755200", "i:3", "-001-01-01T00:00:00.000Z")]
    [DataRow("f:1500000000.5", "f:1.5", "(error)")]
    [DataRow("s:x", "i:3", "(error)")]
    [DataRow("i:1", "s:x", "(error)")]
    [DataRow("empty", "i:3", "(error)")]
    [DataRow("absent", "i:3", "(error)")]
    [DataRow("true", "i:3", "(error)")]
    public void SecondsToGmt_TwoArguments_GivesMillersTimestamp(string seconds, string places, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("sec2gmt", seconds, places);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("i:1500000000", "2017-07-14")]
    [DataRow("f:1500000000.7", "2017-07-14")]
    [DataRow("i:-86401", "1969-12-30")]
    [DataRow("i:-62198755200", "-0001-01-01")]
    [DataRow("s:abc", "abc")]
    [DataRow("empty", "")]
    [DataRow("absent", "(absent)")]
    [DataRow("true", "true")]
    [DataRow("map", "(map)")]
    public void SecondsToGmtDate_Value_GivesMillersDate(string seconds, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("sec2gmtdate", seconds);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("i:1500000000123456789", "2017-07-14T02:40:00Z")]
    [DataRow("i:-1", "1969-12-31T23:59:59Z")]
    [DataRow("f:1.5", "(error)")]
    [DataRow("s:abc", "(error)")]
    [DataRow("empty", "(error)")]
    [DataRow("absent", "(error)")]
    [DataRow("true", "(error)")]
    public void NanosecondsToGmt_OneArgument_GivesMillersTimestamp(string nanoseconds, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("nsec2gmt", nanoseconds);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("i:1500000000123456789", "i:6", "2017-07-14T02:40:00.123456Z")]
    [DataRow("i:1500000000123456789", "i:0", "2017-07-14T02:40:00Z")]
    [DataRow("i:1500000000123456789", "i:12", "2017-07-14T02:40:00.123456789Z")]
    [DataRow("i:1500000000123456789", "i:-2", "2017-07-14T02:40:00Z")]
    [DataRow("i:-1", "i:9", "1969-12-31T23:59:59.999999999Z")]
    [DataRow("i:1", "s:x", "(error)")]
    [DataRow("s:x", "i:3", "x")]
    [DataRow("empty", "i:3", "")]
    [DataRow("absent", "i:3", "(absent)")]
    [DataRow("f:1.5", "i:3", "1.5")]
    [DataRow("true", "i:3", "true")]
    public void NanosecondsToGmt_TwoArguments_GivesMillersTimestamp(string nanoseconds, string places, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("nsec2gmt", nanoseconds, places);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("i:1500000000123456789", "2017-07-14")]
    [DataRow("i:-1", "1969-12-31")]
    [DataRow("f:1.5", "(error)")]
    [DataRow("s:abc", "abc")]
    [DataRow("empty", "")]
    [DataRow("absent", "(absent)")]
    [DataRow("true", "true")]
    [DataRow("map", "(map)")]
    public void NanosecondsToGmtDate_Value_GivesMillersDate(string nanoseconds, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("nsec2gmtdate", nanoseconds);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("s:2017-07-14T02:40:00Z", "1500000000")]
    [DataRow("s:2017-07-14T02:40:00.5Z", "1500000000.5")]
    [DataRow("s:2017-07-14T02:40:00,5Z", "1500000000.5")]
    [DataRow("s:2017-07-14T02:40:00.123456789123Z", "1500000000.1234567")]
    [DataRow("s:1970-01-01T00:00:00Z", "0")]
    [DataRow("s:1600-01-01T00:00:00Z", "-11676096000")]
    [DataRow("s:0001-01-01T00:00:00Z", "-62135596800")]
    [DataRow("s:017-07-14T02:40:00Z", "-61613904000")]
    [DataRow("s:2017-7-4T2:4:0Z", "1499133840")]
    [DataRow("s:2017-07-14 02:40:00", "(error)")]
    [DataRow("s:2017-07-14", "(error)")]
    [DataRow("s:2017-07-14T02:40Z", "(error)")]
    [DataRow("s:2017-07-14T02:40:00", "(error)")]
    [DataRow("s:2017-07-14T02:40:60Z", "(error)")]
    [DataRow("s:2017-02-30T02:40:00Z", "(error)")]
    [DataRow("s:2017-07-14T24:00:00Z", "(error)")]
    [DataRow("s: 2017-07-14T02:40:00Z", "(error)")]
    [DataRow("s:2017-07-14T02:40:00Z ", "(error)")]
    [DataRow("s:2017-07-14t02:40:00z", "(error)")]
    [DataRow("s:2017-07-14T02:40:00+01:00", "(error)")]
    [DataRow("s:12017-07-14T02:40:00Z", "(error)")]
    [DataRow("s:-2017-07-14T02:40:00Z", "(error)")]
    [DataRow("s:2017-007-14T02:40:00Z", "(error)")]
    [DataRow("s:2017-07-14T02:40:00.Z", "(error)")]
    [DataRow("s:2017-07-14T02:40:5.25Z", "(error)")]
    [DataRow("s:abc", "(error)")]
    [DataRow("empty", "(error)")]
    [DataRow("absent", "(error)")]
    [DataRow("i:17", "(error)")]
    public void GmtToSeconds_Text_GivesMillersSeconds(string timestamp, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("gmt2sec", timestamp);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("s:2017-07-14T02:40:00Z", "1500000000000000000")]
    [DataRow("s:2017-07-14T02:40:00.5Z", "1500000000500000000")]
    [DataRow("s:2017-07-14T02:40:00.123456789123Z", "1500000000123456789")]
    [DataRow("s:abc", "(error)")]
    [DataRow("empty", "(error)")]
    [DataRow("absent", "(error)")]
    [DataRow("i:17", "(error)")]
    public void GmtToNanoseconds_Text_GivesMillersNanoseconds(string timestamp, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("gmt2nsec", timestamp);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void GmtToSeconds_Timestamp_IsAFloat()
    {
        MillerValue actual = TimeFunctionCalls.InvokeValue("gmt2sec", TimeFunctionCalls.CreateContext(TimeProvider.System), "s:2017-07-14T02:40:00Z");

        Assert.AreEqual(MillerValueKind.Float, actual.Kind);
    }
}
