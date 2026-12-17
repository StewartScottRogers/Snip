namespace Snip.Gdu.Scanner.Filters;

[TestClass]
public sealed class FileTimeFilterTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    [TestMethod]
    [DataRow("", "", "bad", "", "invalid time filter: invalid --max-age value: invalid duration format \"bad\". Use combinations like 7d, 2h30m, 1y2mo")]
    [DataRow("", "", "", "bad", "invalid time filter: invalid --min-age value: invalid duration format \"bad\". Use combinations like 7d, 2h30m, 1y2mo")]
    [DataRow("bad", "", "", "", "invalid time filter: invalid --since value: invalid time value \"bad\". Use RFC3339 timestamp or YYYY-MM-DD")]
    [DataRow("", "2021-1-1", "", "", "invalid time filter: invalid --until value: invalid time value \"2021-1-1\". Use RFC3339 timestamp or YYYY-MM-DD")]
    [DataRow("", "", "7 D x", "", "invalid time filter: invalid --max-age value: invalid duration format \"7dx\". Use combinations like 7d, 2h30m, 1y2mo")]
    [DataRow("", "", " ", "", "invalid time filter: invalid --max-age value: invalid duration format \"\". Use combinations like 7d, 2h30m, 1y2mo")]
    [DataRow("", "", "1x", "", "invalid time filter: invalid --max-age value: invalid duration format \"1x\". Use combinations like 7d, 2h30m, 1y2mo")]
    [DataRow("", "", "d", "", "invalid time filter: invalid --max-age value: invalid duration format \"d\". Use combinations like 7d, 2h30m, 1y2mo")]
    [DataRow("", "", "1", "", "invalid time filter: invalid --max-age value: invalid duration format \"1\". Use combinations like 7d, 2h30m, 1y2mo")]
    [DataRow("2021-13-01", "", "", "", "invalid time filter: invalid --since value: invalid time value \"2021-13-01\". Use RFC3339 timestamp or YYYY-MM-DD")]
    [DataRow("", "", "99999999999999999999s", "", "invalid time filter: invalid --max-age value: invalid number in duration: 99999999999999999999")]
    public void Create_InvalidValue_GivesGduMessage(string since, string until, string maxAge, string minAge, string expected)
    {
        ScanFilterException failure = Assert.ThrowsExactly<ScanFilterException>(() => FileTimeFilter.Create(since, until, maxAge, minAge, Now, TimeZoneInfo.Utc));

        Assert.AreEqual(expected, failure.Message);
    }

    [TestMethod]
    [DataRow("2026-12-17T11:00:00.5Z", true)]
    [DataRow("2026-12-17T13:00:00+02:00", true)]
    [DataRow("2026-12-17T13:00:00.25+00:00", false)]
    public void IncludesFile_RfcSinceBound_IsInclusive(string since, bool expected)
    {
        FileTimeFilter filter = FileTimeFilter.Create(since, string.Empty, string.Empty, string.Empty, Now, TimeZoneInfo.Utc);

        Assert.AreEqual(expected, filter.IncludesFile(Entry(new DateTimeOffset(2026, 12, 17, 11, 0, 0, 500, TimeSpan.Zero))));
    }

    [TestMethod]
    public void IncludesFile_UntilDate_KeepsTheWholeLocalDay()
    {
        TimeZoneInfo zone = TimeZoneInfo.CreateCustomTimeZone("UTC+2", TimeSpan.FromHours(2), "UTC+2", "UTC+2");
        FileTimeFilter filter = FileTimeFilter.Create(string.Empty, "2021-01-01", string.Empty, string.Empty, Now, zone);

        Assert.IsTrue(filter.IncludesFile(Entry(new DateTimeOffset(2021, 1, 1, 21, 59, 59, TimeSpan.Zero))));
        Assert.IsFalse(filter.IncludesFile(Entry(new DateTimeOffset(2021, 1, 1, 22, 0, 0, TimeSpan.Zero))));
    }

    [TestMethod]
    [DataRow("1s", 1)]
    [DataRow("2M", 120)]
    [DataRow("1h", 3600)]
    [DataRow("1w", 7 * 86400)]
    [DataRow("1MO", 30 * 86400)]
    [DataRow("1y2mo", (365 + 60) * 86400)]
    [DataRow("2h30m", 9000)]
    public void IncludesFile_MaxAge_KeepsFilesNoOlderThanTheDuration(string maxAge, long seconds)
    {
        FileTimeFilter filter = FileTimeFilter.Create(string.Empty, string.Empty, maxAge, string.Empty, Now, TimeZoneInfo.Utc);

        Assert.IsTrue(filter.IncludesFile(Entry(Now.AddSeconds(-seconds))));
        Assert.IsFalse(filter.IncludesFile(Entry(Now.AddSeconds(-seconds - 1))));
    }

    [TestMethod]
    public void Create_AgeOfCenturies_ReachesBackThatFar()
    {
        FileTimeFilter filter = FileTimeFilter.Create(string.Empty, string.Empty, "100000d", string.Empty, Now, TimeZoneInfo.Utc);

        Assert.IsTrue(filter.IncludesFile(Entry(new DateTimeOffset(1800, 1, 1, 0, 0, 0, TimeSpan.Zero))));
        Assert.IsFalse(filter.IncludesFile(Entry(new DateTimeOffset(1700, 1, 1, 0, 0, 0, TimeSpan.Zero))));
        Assert.IsTrue(filter.IncludesDirectory(Entry(Now)));
    }

    [TestMethod]
    public void Create_NullArgument_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FileTimeFilter.Create(null!, string.Empty, string.Empty, string.Empty, Now, TimeZoneInfo.Utc));
        Assert.ThrowsExactly<ArgumentNullException>(() => FileTimeFilter.Create(string.Empty, null!, string.Empty, string.Empty, Now, TimeZoneInfo.Utc));
        Assert.ThrowsExactly<ArgumentNullException>(() => FileTimeFilter.Create(string.Empty, string.Empty, null!, string.Empty, Now, TimeZoneInfo.Utc));
        Assert.ThrowsExactly<ArgumentNullException>(() => FileTimeFilter.Create(string.Empty, string.Empty, string.Empty, null!, Now, TimeZoneInfo.Utc));
        Assert.ThrowsExactly<ArgumentNullException>(() => FileTimeFilter.Create(string.Empty, string.Empty, string.Empty, string.Empty, Now, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => FileTimeFilter.Create(string.Empty, string.Empty, string.Empty, string.Empty, Now, TimeZoneInfo.Utc).IncludesFile(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => GduDuration.ParseNanoseconds(null!));
        Assert.AreEqual("empty duration", Assert.ThrowsExactly<FormatException>(() => GduDuration.ParseNanoseconds(string.Empty)).Message);
    }

    private static ScanEntry Entry(DateTimeOffset modified) => new("f", "/f", ScanEntryKind.RegularFile, 1, 1, modified);
}
