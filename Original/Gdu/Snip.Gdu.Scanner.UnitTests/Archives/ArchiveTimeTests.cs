namespace Snip.Gdu.Scanner.Archives;

[TestClass]
public sealed class ArchiveTimeTests
{
    [TestMethod]
    public void FromUnixSeconds_InsideTheYearsHeld_IsThatTime()
    {
        Assert.AreEqual(ArchiveBytes.Modified, ArchiveTime.FromUnixSeconds(1577934244));
        Assert.AreEqual(DateTimeOffset.UnixEpoch.AddSeconds(-1.5), ArchiveTime.FromUnixSeconds(-1, -5_000_000));
    }

    [TestMethod]
    public void FromUnixSeconds_OutsideTheYearsHeld_IsTheNearestTime()
    {
        Assert.AreEqual(DateTimeOffset.MaxValue, ArchiveTime.FromUnixSeconds(long.MaxValue));
        Assert.AreEqual(DateTimeOffset.MinValue, ArchiveTime.FromUnixSeconds(long.MinValue));
    }

    [TestMethod]
    public void FromWindowsTicks_CountsFrom1601()
    {
        Assert.AreEqual(new DateTimeOffset(1601, 1, 1, 0, 0, 1, TimeSpan.Zero), ArchiveTime.FromWindowsTicks(10_000_000));
        Assert.AreEqual(DateTimeOffset.MaxValue, ArchiveTime.FromWindowsTicks(long.MaxValue));
    }

    [TestMethod]
    [DataRow((40 << 9) | (1 << 5) | 2, (3 << 11) | (4 << 5) | 2, "2020-01-02T03:04:04")]
    [DataRow(0, 0, "1979-11-30T00:00:00")]
    [DataRow(0xffff, 0xffff, "2108-04-01T08:04:02")]
    public void FromMsDos_OutOfRangeParts_CarryOverAsInGo(int date, int time, string expected)
    {
        DateTimeOffset actual = ArchiveTime.FromMsDos(date, time);

        Assert.AreEqual(expected, actual.ToString("yyyy-MM-dd'T'HH:mm:ss"));
    }
}
