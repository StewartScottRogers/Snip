using Snip.Gdu.Options;

namespace Snip.Gdu;

[TestClass]
public sealed class GduTimeFilterTextTests
{
    private static readonly TimeZoneInfo West = TimeZoneInfo.CreateCustomTimeZone("west", TimeSpan.FromHours(-7), "west", "west");
    private static readonly GduTimeBound Date = new(null, new DateOnly(2026, 1, 1));
    private static readonly GduTimeBound Instant = new(new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero), null);

    [TestMethod]
    public void Format_NoBound_IsEmpty() => Assert.AreEqual(string.Empty, GduTimeFilterText.Format(new GduTimeFilter([], []), West));

    [TestMethod]
    public void Format_Dates_AreMarkedAsSuch() =>
        Assert.AreEqual(" Filtered by: time=mtime; since=2026-01-01 (date-only)", GduTimeFilterText.Format(new GduTimeFilter([Date], []), West));

    [TestMethod]
    public void Format_Instants_AreInTheLocalZone()
    {
        Assert.AreEqual(
            " Filtered by: time=mtime; since=2026-01-01T03:00:00-07:00; until=2026-01-01 (date-only)",
            GduTimeFilterText.Format(new GduTimeFilter([Instant], [Date]), West));
        Assert.AreEqual(" Filtered by: time=mtime; until=2026-01-01T10:00:00Z", GduTimeFilterText.Format(new GduTimeFilter([], [Instant]), TimeZoneInfo.Utc));
    }
}
