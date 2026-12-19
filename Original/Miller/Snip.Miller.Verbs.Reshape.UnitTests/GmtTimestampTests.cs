namespace Snip.Miller.Verbs.Reshape;

[TestClass]
// Every answer measured on mlr 6.24.0 with sec2gmt (--nanos for the nanosecond rows).
public sealed class GmtTimestampTests
{
    [TestMethod]
    [DataRow(0L, 0, "1970-01-01T00:00:00Z")]
    [DataRow(-1L, 3, "1969-12-31T23:59:59.999Z")]
    [DataRow(-86_401L, 1, "1969-12-31T23:59:59.9Z")]
    [DataRow(1_700_000_000_123_000_000L, 9, "2023-11-14T22:13:20.123000000Z")]
    public void FromEpochNanoseconds_Instant_WritesGoTimestamp(long nanoseconds, int places, string expected)
    {
        string timestamp = GmtTimestamp.FromEpochNanoseconds(nanoseconds, places);

        Assert.AreEqual(expected, timestamp);
    }

    [TestMethod]
    [DataRow(-62_135_596_801.0, 0, "0000-12-31T23:59:59Z")]
    [DataRow(-62_198_755_200.0, 0, "-001-01-01T00:00:00Z")]
    [DataRow(253_402_300_800.0, 2, "10000-01-01T00:00:00.00Z")]
    [DataRow(-1.5, 3, "1969-12-31T23:59:58.500Z")]
    public void FromEpochSeconds_Instant_WritesGoTimestamp(double seconds, int places, string expected)
    {
        string timestamp = GmtTimestamp.FromEpochSeconds(seconds, places);

        Assert.AreEqual(expected, timestamp);
    }
}
