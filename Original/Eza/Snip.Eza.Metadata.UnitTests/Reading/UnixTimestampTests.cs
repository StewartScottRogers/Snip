using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Metadata.UnitTests.Reading;

[TestClass]
public sealed class UnixTimestampTests
{
    [TestMethod]
    public void ToTime_SecondsAndNanoseconds_KeepsThemTo100Nanoseconds() =>
        Assert.AreEqual(
            new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.Zero).AddTicks(1_234_567),
            UnixTimestamp.ToTime(1_577_934_245, 123_456_789));

    [TestMethod]
    [DataRow(long.MinValue)]
    [DataRow(-62_135_596_800L, DisplayName = "the first second DateTimeOffset holds")]
    [DataRow(253_402_300_799L, DisplayName = "the last second DateTimeOffset holds")]
    [DataRow(300_000_000_000L, DisplayName = "the year 11476, which tmpfs stores")]
    public void ToTime_TimeAtOrBeyondTheEndsOfTheCalendar_IsNull(long seconds) =>
        Assert.IsNull(UnixTimestamp.ToTime(seconds, 0));
}
