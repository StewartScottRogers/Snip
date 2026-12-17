namespace Snip.Eza.Metadata.UnitTests;

[TestClass]
public sealed class RelativeTimeFormatterTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 4, 59, 40, TimeSpan.FromHours(-7));

    [TestMethod]
    [DataRow(-60L, "now")]
    [DataRow(0L, "now")]
    [DataRow(1L, "1 second")]
    [DataRow(57L, "57 seconds")]
    [DataRow(60L, "1 minute")]
    [DataRow(119L, "1 minute")]
    [DataRow(129L, "2 minutes")]
    [DataRow(3599L, "59 minutes")]
    [DataRow(3600L, "1 hour")]
    [DataRow(5400L, "1 hour")]
    [DataRow(7200L, "2 hours")]
    [DataRow(86399L, "23 hours")]
    [DataRow(86400L, "1 day")]
    [DataRow(129600L, "1 day")]
    [DataRow(518400L, "6 days")]
    [DataRow(604800L, "1 week")]
    [DataRow(907200L, "1 week")]
    [DataRow(2160000L, "3 weeks")]
    [DataRow(2592000L, "4 weeks")]
    [DataRow(2628002L, "4 weeks")]
    [DataRow(2628050L, "1 month")]
    [DataRow(5184000L, "1 month")]
    [DataRow(15552000L, "5 months")]
    [DataRow(31536032L, "11 months")]
    [DataRow(31536038L, "1 year")]
    [DataRow(63072000L, "1 year")]
    [DataRow(315360009L, "9 years")]
    [DataRow(315361000L, "10 years")]
    public void Format_ElapsedSeconds_MatchesEza(long secondsAgo, string expected)
    {
        string text = RelativeTimeFormatter.Format(Now.AddSeconds(-secondsAgo), Now);

        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    public void Format_FractionOfASecond_RoundsDown()
    {
        string text = RelativeTimeFormatter.Format(Now.AddMilliseconds(-1999), Now);

        Assert.AreEqual("1 second", text);
    }
}
