namespace Snip.Fd.Filters.UnitTests;

/// <summary>Builds the entries the tests filter.</summary>
internal static class FilterEntries
{
    public static readonly DateTimeOffset Noon = new(2020, 6, 15, 12, 0, 0, TimeSpan.Zero);

    public static FilterEntry File(string name, long length = 0, bool executable = false) =>
        new(name, EntryKind.File, length, Noon, executable, length == 0);

    public static FilterEntry Directory(string name, bool empty = false) =>
        new(name, EntryKind.Directory, null, Noon, false, empty);

    public static FilterEntry Of(EntryKind kind) => new("x", kind, 0, Noon, false, false);

    public static FilterEntry OwnedBy(uint? userId, uint? groupId) => File("x") with { UserId = userId, GroupId = groupId };

    public static FilterEntry ModifiedAt(DateTimeOffset time) => new("x", EntryKind.File, 0, time, false, true);
}

/// <summary>A clock fixed at one instant in one time zone.</summary>
internal sealed class FixedClock(DateTimeOffset now, TimeZoneInfo zone) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;

    public override TimeZoneInfo LocalTimeZone => zone;
}
