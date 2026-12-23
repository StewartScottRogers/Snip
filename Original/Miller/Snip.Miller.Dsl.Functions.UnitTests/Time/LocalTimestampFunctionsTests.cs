namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// Expected values measured with <c>mlr -n put 'end{print ...}'</c> on mlr 6.24.0 for Linux, local zone
/// America/Phoenix; zones come from <see cref="FixedTimeZoneLookup"/>, so they hold on every platform.
/// </summary>
[TestClass]
public sealed class LocalTimestampFunctionsTests
{
    [TestMethod]
    [DataRow("i:0", "1969-12-31 17:00:00")]
    [DataRow("s:abc", "abc")]
    [DataRow("empty", "")]
    [DataRow("absent", "(absent)")]
    [DataRow("true", "true")]
    [DataRow("map", "(map)")]
    public void SecondsToLocalTime_OneArgument_GivesLocalTimestamp(string seconds, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("sec2localtime", seconds);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("i:0", "i:3", "1969-12-31 17:00:00.000")]
    [DataRow("s:abc", "i:3", "abc")]
    [DataRow("i:0", "s:x", "(error)")]
    public void SecondsToLocalTime_TwoArguments_GivesLocalTimestampWithPlaces(string seconds, string places, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("sec2localtime", seconds, places);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("i:0", "i:0", "s:Asia/Tokyo", "1970-01-01 09:00:00")]
    [DataRow("f:1500000000.123456", "i:3", "s:Asia/Tokyo", "2017-07-14 11:40:00.123")]
    [DataRow("f:1500000000.123456", "i:0", "s:Asia/Tokyo", "2017-07-14 11:40:00")]
    [DataRow("f:1500000000.123456", "i:12", "s:Asia/Tokyo", "2017-07-14 11:40:00.123456001")]
    [DataRow("i:1500000000", "i:-2", "s:Asia/Tokyo", "2017-07-14 11:40:00")]
    [DataRow("f:-1.5", "i:3", "s:America/Sao_Paulo", "1969-12-31 20:59:58.500")]
    [DataRow("i:-1", "i:0", "s:Asia/Tokyo", "1970-01-01 08:59:59")]
    [DataRow("i:253402300800", "i:0", "s:Asia/Tokyo", "10000-01-01 09:00:00")]
    [DataRow("i:-62198755200", "i:0", "s:UTC", "-001-01-01 00:00:00")]
    [DataRow("i:-62198755200", "i:3", "s:UTC", "-001-01-01 00:00:00.000")]
    [DataRow("i:0", "i:0", "empty", "1970-01-01 00:00:00")]
    [DataRow("i:0", "i:0", "s:Local", "1969-12-31 17:00:00")]
    [DataRow("s:abc", "i:0", "s:Asia/Tokyo", "abc")]
    [DataRow("empty", "i:0", "s:Asia/Tokyo", "")]
    [DataRow("absent", "i:0", "s:Asia/Tokyo", "(absent)")]
    [DataRow("i:0", "f:1.5", "s:Asia/Tokyo", "(error)")]
    [DataRow("i:0", "s:x", "s:Asia/Tokyo", "(error)")]
    [DataRow("i:0", "i:0", "s:Bogus/Zone", "(error)")]
    [DataRow("i:0", "i:0", "i:3", "(error)")]
    public void SecondsToLocalTime_ThreeArguments_GivesTimestampInZone(string seconds, string places, string zone, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("sec2localtime", seconds, places, zone);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("Local")]
    [DataRow(":Local")]
    public void SecondsToLocalTime_TzIsLocal_GivesTheHostsZone(string tz)
    {
        string actual = LocalTimeFunctionCalls.InvokeWithTz(tz, "sec2localtime", "i:0");

        Assert.AreEqual("1969-12-31 17:00:00", actual);
    }

    [TestMethod]
    public void SecondsToLocalTime_TzNamesNoZone_GivesError()
    {
        string actual = LocalTimeFunctionCalls.InvokeWithTz("Bogus/Zone", "sec2localtime", "i:0");

        Assert.AreEqual("(error)", actual);
    }

    [TestMethod]
    [DataRow("i:0", "1969-12-31 17:00:00")]
    [DataRow("f:1.5", "1.5")]
    [DataRow("s:abc", "abc")]
    public void NanosecondsToLocalTime_OneArgument_GivesLocalTimestamp(string nanoseconds, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("nsec2localtime", nanoseconds);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("i:0", "i:4", "1969-12-31 17:00:00.0000")]
    [DataRow("f:1.5", "i:3", "1.5")]
    [DataRow("i:0", "s:x", "(error)")]
    public void NanosecondsToLocalTime_TwoArguments_GivesLocalTimestampWithPlaces(string nanoseconds, string places, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("nsec2localtime", nanoseconds, places);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("i:1500000000123456789", "i:6", "s:Asia/Tokyo", "2017-07-14 11:40:00.123456")]
    [DataRow("i:1500000000123456789", "i:0", "s:Asia/Tokyo", "2017-07-14 11:40:00")]
    [DataRow("i:-1500000000123456789", "i:6", "s:Asia/Tokyo", "1922-06-21 06:19:59.876543")]
    [DataRow("f:1.5", "i:0", "s:Asia/Tokyo", "1.5")]
    [DataRow("s:abc", "i:0", "s:Asia/Tokyo", "abc")]
    [DataRow("empty", "i:0", "s:Asia/Tokyo", "")]
    [DataRow("absent", "i:0", "s:Asia/Tokyo", "(absent)")]
    [DataRow("i:0", "s:x", "s:Asia/Tokyo", "(error)")]
    [DataRow("i:0", "i:0", "s:Bogus/Zone", "(error)")]
    [DataRow("i:0", "i:0", "i:3", "(error)")]
    public void NanosecondsToLocalTime_ThreeArguments_GivesTimestampInZone(string nanoseconds, string places, string zone, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("nsec2localtime", nanoseconds, places, zone);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("i:1500000000", "2017-07-13")]
    [DataRow("s:abc", "abc")]
    public void SecondsToLocalDate_OneArgument_GivesLocalDate(string seconds, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("sec2localdate", seconds);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("i:1500000000", "s:Asia/Tokyo", "2017-07-14")]
    [DataRow("f:1.7", "s:Asia/Tokyo", "1970-01-01")]
    [DataRow("i:0", "empty", "1970-01-01")]
    [DataRow("s:abc", "s:Asia/Tokyo", "abc")]
    [DataRow("empty", "s:Asia/Tokyo", "")]
    [DataRow("absent", "s:Asia/Tokyo", "(absent)")]
    [DataRow("i:0", "s:Bogus/Zone", "(error)")]
    [DataRow("i:0", "i:3", "(error)")]
    public void SecondsToLocalDate_TwoArguments_GivesDateInZone(string seconds, string zone, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("sec2localdate", seconds, zone);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void NanosecondsToLocalDate_OneArgument_GivesLocalDate()
    {
        string actual = LocalTimeFunctionCalls.Invoke("nsec2localdate", "i:1500000000123456789");

        Assert.AreEqual("2017-07-13", actual);
    }

    [TestMethod]
    [DataRow("i:1500000000123456789", "s:Asia/Tokyo", "2017-07-14")]
    [DataRow("f:1.5", "s:Asia/Tokyo", "(error)")]
    [DataRow("s:abc", "s:Asia/Tokyo", "abc")]
    [DataRow("empty", "s:Asia/Tokyo", "")]
    [DataRow("i:0", "s:Bogus/Zone", "(error)")]
    [DataRow("i:0", "i:3", "(error)")]
    public void NanosecondsToLocalDate_TwoArguments_GivesDateInZone(string nanoseconds, string zone, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("nsec2localdate", nanoseconds, zone);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("s:1970-01-01T00:00:00Z", "1969-12-31 17:00:00")]
    [DataRow("s:abc", "(error)")]
    [DataRow("empty", "(error)")]
    [DataRow("i:3", "(error)")]
    [DataRow("absent", "(error)")]
    public void GmtToLocalTime_OneArgument_GivesLocalTimestamp(string timestamp, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("gmt2localtime", timestamp);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("s:1970-01-01T00:00:00Z", "s:Asia/Tokyo", "1970-01-01 09:00:00")]
    [DataRow("s:abc", "s:Asia/Tokyo", "(error)")]
    [DataRow("empty", "s:Asia/Tokyo", "(error)")]
    [DataRow("i:3", "s:Asia/Tokyo", "(error)")]
    [DataRow("s:1970-01-01T00:00:00Z", "s:Bogus/Zone", "(error)")]
    [DataRow("s:1970-01-01T00:00:00Z", "i:3", "(error)")]
    public void GmtToLocalTime_TwoArguments_GivesTimestampInZone(string timestamp, string zone, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("gmt2localtime", timestamp, zone);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow(null, "s:1970-01-01 00:00:00", "1970-01-01T00:00:00Z")]
    [DataRow("Asia/Tokyo", "s:1970-01-01 00:00:00", "1969-12-31T15:00:00Z")]
    [DataRow(null, "i:3", "(error)")]
    public void LocalTimeToGmt_OneArgument_ParsesInTzZone(string? tz, string timestamp, string expected)
    {
        string actual = LocalTimeFunctionCalls.InvokeWithTz(tz, "localtime2gmt", timestamp);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("s:1970-01-01 00:00:00", "s:Asia/Tokyo", "1969-12-31T15:00:00Z")]
    [DataRow("s:2017-07-14 11:40:00", "s:America/Sao_Paulo", "2017-07-14T14:40:00Z")]
    [DataRow("s:abc", "s:Asia/Tokyo", "(error)")]
    [DataRow("empty", "s:Asia/Tokyo", "(error)")]
    [DataRow("i:3", "s:Asia/Tokyo", "(error)")]
    [DataRow("absent", "s:Asia/Tokyo", "(error)")]
    [DataRow("s:1970-01-01 00:00:00", "s:Bogus/Zone", "(error)")]
    [DataRow("s:1970-01-01 00:00:00", "i:3", "(error)")]
    public void LocalTimeToGmt_TwoArguments_ParsesInZone(string timestamp, string zone, string expected)
    {
        string actual = LocalTimeFunctionCalls.Invoke("localtime2gmt", timestamp, zone);

        Assert.AreEqual(expected, actual);
    }
}
