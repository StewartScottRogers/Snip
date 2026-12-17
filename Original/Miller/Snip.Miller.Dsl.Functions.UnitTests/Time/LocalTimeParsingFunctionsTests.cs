namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// Expected values measured with <c>mlr -n put 'end{print ...}'</c> on mlr 6.24.0 for Linux, local zone
/// America/Phoenix; zones come from <see cref="FixedTimeZoneLookup"/>, so they hold on every platform.
/// </summary>
[TestClass]
public sealed class LocalTimeParsingFunctionsTests
{
    [TestMethod]
    [DataRow(null, "i:1500000000", "s:%Y %Z %z", "2017 MST -0700")]
    [DataRow("Asia/Tokyo", "i:1500000000", "s:%Y %Z %z", "2017 JST +0900")]
    [DataRow("", "i:0", "s:%Y %Z", "1970 UTC")]
    [DataRow(":Asia/Tokyo", "i:0", "s:%H %Z", "09 JST")]
    [DataRow("Bogus/Zone", "i:0", "s:%Y", "(error)")]
    [DataRow(null, "empty", "i:3", "")]
    [DataRow(null, "s:abc", "i:3", "(error)")]
    public void FormatSecondsLocal_TwoArguments_FormatsInLocalZone(string? tz, string seconds, string format, string expected)
    {
        string actual = LocalTimeFunctionCalls.InvokeWithTz(tz, "strftime_local", seconds, format);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("f:1500000000.123456", "s:%Y-%m-%d %H:%M:%6S %Z %z %s", "s:Asia/Istanbul", "2017-07-14 05:40:00.123456 +03 +0300 1500000000")]
    [DataRow("i:1500000000", "s:%Y-%m-%d %H:%M:%S %Z %z", "s:America/Sao_Paulo", "2017-07-13 23:40:00 -03 -0300")]
    [DataRow("i:1500000000", "s:%Y-%m-%d %H:%M:%S %Z %z", "s:America/New_York", "2017-07-13 22:40:00 EDT -0400")]
    [DataRow("i:1500000000", "s:%Y-%m-%d %H:%M:%S %Z %z", "s:UTC", "2017-07-14 02:40:00 UTC +0000")]
    [DataRow("i:1500000000", "s:%Z %z", "s:Etc/GMT+5", "-05 -0500")]
    [DataRow("i:1500000000", "s:%c %Z", "s:Asia/Tokyo", "Fri Jul 14 11:40:00 2017 JST")]
    [DataRow("i:0", "s:%Y-%m-%d %H:%M:%S %Z", "s:Asia/Tokyo", "1970-01-01 09:00:00 JST")]
    [DataRow("i:-62198755200", "s:%Y", "s:UTC", "-0001")]
    [DataRow("empty", "s:%Y", "s:Asia/Tokyo", "")]
    [DataRow("empty", "i:3", "s:Asia/Tokyo", "")]
    [DataRow("s:abc", "s:%Y", "s:Asia/Tokyo", "(error)")]
    [DataRow("absent", "s:%Y", "s:Asia/Tokyo", "(error)")]
    [DataRow("i:0", "i:3", "s:Asia/Tokyo", "(error)")]
    [DataRow("i:0", "s:%Q", "s:Asia/Tokyo", "(error)")]
    [DataRow("i:0", "s:%Y", "s:Bogus/Zone", "(error)")]
    [DataRow("i:0", "s:%Y", "i:3", "(error)")]
    [DataRow("empty", "s:%Y", "s:Bogus/Zone", "(error)")]
    [DataRow("empty", "s:%Y", "i:3", "(error)")]
    public void FormatSecondsLocal_ThreeArguments_FormatsInZone(string seconds, string format, string zone, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("strftime_local", seconds, format, zone);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void FormatNanosecondsLocal_TwoArguments_FormatsInLocalZone()
    {
        string actual = LocalTimeFunctionCalls.Invoke("strfntime_local", "i:1500000000123456789", "s:%Y-%m-%d %H:%M:%S %Z");

        Assert.AreEqual("2017-07-13 19:40:00 MST", actual);
    }

    [TestMethod]
    [DataRow("i:1500000000123456789", "s:%Y-%m-%d %H:%M:%9S %Z %z %s %N", "s:Asia/Istanbul", "2017-07-14 05:40:00.123456789 +03 +0300 1500000000 123456789")]
    [DataRow("f:1.5", "s:%Y", "s:Asia/Tokyo", "(error)")]
    [DataRow("empty", "s:%Y", "s:Asia/Tokyo", "")]
    [DataRow("s:abc", "s:%Y", "s:Asia/Tokyo", "(error)")]
    [DataRow("i:0", "i:3", "s:Asia/Tokyo", "(error)")]
    [DataRow("i:0", "s:%Y", "s:Bogus/Zone", "(error)")]
    public void FormatNanosecondsLocal_ThreeArguments_FormatsInZone(string nanoseconds, string format, string zone, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("strfntime_local", nanoseconds, format, zone);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow(null, "s:2015-08-28 13:33:21", "s:%Y-%m-%d %H:%M:%S", "1440768801")]
    [DataRow("", "s:2015-08-28 13:33:21", "s:%Y-%m-%d %H:%M:%S", "1440768801")]
    [DataRow("Asia/Tokyo", "s:2015-08-28 13:33:21", "s:%Y-%m-%d %H:%M:%S", "1440736401")]
    [DataRow(null, "s:1970-01-01 00:00:00 -0400", "s:%Y-%m-%d %H:%M:%S %z", "14400")]
    [DataRow("Bogus/Zone", "s:2015", "s:%Y", "(error)")]
    [DataRow(null, "i:2015", "s:%Y", "(error)")]
    [DataRow(null, "s:2015", "i:3", "(error)")]
    public void ParseSecondsLocal_TwoArguments_ParsesInTzZone(string? tz, string text, string format, string expected)
    {
        string actual = LocalTimeFunctionCalls.InvokeWithTz(tz, "strptime_local", text, format);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("s:2015-08-28T13:33:21Z", "s:%Y-%m-%dT%H:%M:%SZ", "s:Asia/Istanbul", "1440758001")]
    [DataRow("s:2015-08-28 13:33:21", "s:%Y-%m-%d %H:%M:%S", "s:Asia/Istanbul", "1440758001")]
    [DataRow("s:2015-08-28 13:33:21.345", "s:%Y-%m-%d %H:%M:%S", "s:Asia/Istanbul", "(error)")]
    [DataRow("s:2015-08-28 13:33:21 +0300", "s:%Y-%m-%d %H:%M:%S %z", "s:Asia/Tokyo", "1440758001")]
    [DataRow("s:2015-08-28 13:33:21 JST", "s:%Y-%m-%d %H:%M:%S %Z", "s:Asia/Tokyo", "1440736401")]
    [DataRow("s:2015-08-28 13:33:21 EST", "s:%Y-%m-%d %H:%M:%S %Z", "s:Asia/Tokyo", "1440768801")]
    [DataRow("s:2015-08-28 13:33:21 UTC", "s:%Y-%m-%d %H:%M:%S %Z", "s:Asia/Tokyo", "1440768801")]
    [DataRow("s:2017-03-12 02:30:00", "s:%Y-%m-%d %H:%M:%S", "s:America/New_York", "1489300200")]
    [DataRow("s:2017-11-05 01:30:00", "s:%Y-%m-%d %H:%M:%S", "s:America/New_York", "1509859800")]
    [DataRow("s:12/31/98 11:59 PM +0530", "s:%m/%d/%y %I:%M %p %z", "s:Asia/Tokyo", "915128940")]
    [DataRow("s:2015", "s:%Y", "s:Asia/Tokyo", "1420038000")]
    [DataRow("s:abc", "s:%Y", "s:Asia/Tokyo", "(error)")]
    [DataRow("empty", "s:%Y", "s:Asia/Tokyo", "(error)")]
    [DataRow("i:2015", "s:%Y", "s:Asia/Tokyo", "(error)")]
    [DataRow("absent", "s:%Y", "s:Asia/Tokyo", "(error)")]
    [DataRow("s:2015", "i:3", "s:Asia/Tokyo", "(error)")]
    [DataRow("s:2015", "s:%Y", "i:3", "(error)")]
    [DataRow("s:2015", "s:%Y", "s:Bogus/Zone", "(error)")]
    [DataRow("s:2015", "s:%Y", "empty", "(error)")]
    public void ParseSecondsLocal_ThreeArguments_ParsesInZone(string text, string format, string zone, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("strptime_local", text, format, zone);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("s:2015-08-28 13:33:21", "s:%Y-%m-%d %H:%M:%S", "1440768801000000000")]
    [DataRow("i:2015", "s:%Y", "(error)")]
    public void ParseNanosecondsLocal_TwoArguments_ParsesInTzZone(string text, string format, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("strpntime_local", text, format);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("s:2015-08-28 13:33:21.345", "s:%Y-%m-%d %H:%M:%S", "s:Asia/Istanbul", "(error)")]
    [DataRow("s:2015-08-28 13:33:21", "s:%Y-%m-%d %H:%M:%S", "s:Asia/Istanbul", "1440758001000000000")]
    [DataRow("s:abc", "s:%Y", "s:Asia/Tokyo", "(error)")]
    [DataRow("s:2015", "s:%Y", "s:Bogus/Zone", "(error)")]
    public void ParseNanosecondsLocal_ThreeArguments_ParsesInZone(string text, string format, string zone, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("strpntime_local", text, format, zone);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow(null, "s:2001-02-03 04:05:06", "981173106")]
    [DataRow("Asia/Tokyo", "s:2001-02-03 04:05:06", "981140706")]
    [DataRow(null, "i:3", "(error)")]
    [DataRow(null, "empty", "(error)")]
    public void LocalTimeToSeconds_OneArgument_ParsesInTzZone(string? tz, string timestamp, string expected)
    {
        string actual = LocalTimeFunctionCalls.InvokeWithTz(tz, "localtime2sec", timestamp);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("s:2001-02-03 04:05:06", "s:Asia/Tokyo", "981140706")]
    [DataRow("s:2001-02-03 04:05:06.5", "s:Asia/Istanbul", "(error)")]
    [DataRow("s:abc", "s:Asia/Istanbul", "(error)")]
    [DataRow("empty", "s:Asia/Istanbul", "(error)")]
    [DataRow("i:3", "s:Asia/Istanbul", "(error)")]
    [DataRow("s:2001-02-03 04:05:06", "i:3", "(error)")]
    [DataRow("s:2001-02-03 04:05:06", "empty", "(error)")]
    [DataRow("s:2001-02-03 04:05:06", "s:Bogus/Zone", "(error)")]
    public void LocalTimeToSeconds_TwoArguments_ParsesInZone(string timestamp, string zone, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("localtime2sec", timestamp, zone);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow(null, "s:2001-02-03 04:05:06", "981173106000000000")]
    [DataRow("Asia/Tokyo", "s:2001-02-03 04:05:06", "981140706000000000")]
    [DataRow(null, "i:3", "(error)")]
    public void LocalTimeToNanoseconds_OneArgument_ParsesInTzZone(string? tz, string timestamp, string expected)
    {
        string actual = LocalTimeFunctionCalls.InvokeWithTz(tz, "localtime2nsec", timestamp);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("s:2001-02-03 04:05:06", "s:Asia/Tokyo", "981140706000000000")]
    [DataRow("empty", "s:Asia/Istanbul", "(error)")]
    public void LocalTimeToNanoseconds_TwoArguments_ParsesInZone(string timestamp, string zone, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("localtime2nsec", timestamp, zone);

        Assert.AreEqual(expected, actual);
    }
}
