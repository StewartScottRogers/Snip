namespace Snip.Gdu.Options;

[TestClass]
public sealed class GduTimeFilterTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private static string? Error(GduOptions options)
    {
        Assert.IsNull(GduTimeFilter.Parse(options, Now, out string? error));
        return error;
    }

    [TestMethod]
    public void Parse_BadValues_GiveGdusMessages()
    {
        GduOptions none = new();

        Assert.AreEqual("invalid time filter: invalid --since value: invalid time value \"bad\". Use RFC3339 timestamp or YYYY-MM-DD", Error(none with { Since = "bad" }));
        Assert.AreEqual("invalid time filter: invalid --until value: invalid time value \"bad\". Use RFC3339 timestamp or YYYY-MM-DD", Error(none with { Until = "bad" }));
        Assert.AreEqual("invalid time filter: invalid --max-age value: invalid duration format \"bad\". Use combinations like 7d, 2h30m, 1y2mo", Error(none with { MaxAge = "bad" }));
        Assert.AreEqual("invalid time filter: invalid --min-age value: invalid duration format \"bad\". Use combinations like 7d, 2h30m, 1y2mo", Error(none with { MinAge = "bad" }));
        Assert.AreEqual("invalid time filter: invalid --min-age value: invalid duration format \"7dx\". Use combinations like 7d, 2h30m, 1y2mo", Error(none with { MinAge = "7D x" }));
        Assert.AreEqual("invalid time filter: invalid --max-age value: invalid duration format \"7\". Use combinations like 7d, 2h30m, 1y2mo", Error(none with { MaxAge = "7" }));
        Assert.AreEqual("invalid time filter: invalid --max-age value: invalid duration format \"1mo2\". Use combinations like 7d, 2h30m, 1y2mo", Error(none with { MaxAge = "1mo2" }));
        Assert.AreEqual("invalid time filter: invalid --since value: invalid time value \"2020-01-01T01:00:00\". Use RFC3339 timestamp or YYYY-MM-DD", Error(none with { Since = "2020-01-01T01:00:00" }));
        Assert.AreEqual("invalid time filter: invalid --since value: invalid time value \"2020-1-1\". Use RFC3339 timestamp or YYYY-MM-DD", Error(none with { Since = "2020-1-1" }));
        Assert.AreEqual("invalid time filter: invalid --max-age value: invalid number in duration: 99999999999999999999", Error(none with { MaxAge = "99999999999999999999d" }));
        Assert.AreEqual("invalid time filter: invalid --since value: invalid time value \"2020-13-01\". Use RFC3339 timestamp or YYYY-MM-DD", Error(none with { Since = "2020-13-01" }));
    }

    [TestMethod]
    public void Parse_GoodValues_GiveBounds()
    {
        GduOptions options = new() { Since = "2020-01-01T01:00:00-07:00", Until = "2025-08-11", MaxAge = "1y2mo1w1d1h1m1s", MinAge = "2h30m" };

        GduTimeFilter filter = GduTimeFilter.Parse(options, Now, out string? error)!;

        Assert.IsNull(error);
        Assert.IsFalse(filter.IsEmpty);
        Assert.AreEqual(new DateTimeOffset(2020, 1, 1, 8, 0, 0, TimeSpan.Zero), filter.Since[0].Instant);
        Assert.AreEqual(new DateOnly(2025, 8, 11), filter.Until[0].Date);
        TimeSpan maxAge = TimeSpan.FromDays(365 + 60 + 7 + 1) + new TimeSpan(1, 1, 1);
        Assert.AreEqual(Now - maxAge, filter.Since[1].Instant);
        Assert.AreEqual(Now - new TimeSpan(2, 30, 0), filter.Until[1].Instant);
    }

    [TestMethod]
    public void Parse_NoValues_IsEmpty()
    {
        Assert.IsTrue(GduTimeFilter.Parse(new GduOptions(), Now, out _)!.IsEmpty);
    }

    [TestMethod]
    public void Parse_HugeDurations_ClampToTheCalendar()
    {
        GduTimeFilter filter = GduTimeFilter.Parse(new GduOptions { MaxAge = "9000000000000000000s", MinAge = "200000000000y" }, Now, out _)!;

        Assert.HasCount(1, filter.Since);
        Assert.HasCount(1, filter.Until);
    }

    [TestMethod]
    public void Parse_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => GduTimeFilter.Parse(null!, Now, out _));
    }
}
