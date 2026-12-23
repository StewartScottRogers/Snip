namespace Snip.Gdu.Scanner.Archives;

/// <summary>Turns the times archives hold into modification times. One outside the years 1 to 9999 becomes the nearest time inside them.</summary>
internal static class ArchiveTime
{
    private static readonly long WindowsEpochTicks = new DateTime(1601, 1, 1, 0, 0, 0, DateTimeKind.Utc).Ticks;

    /// <summary>Gets the time some seconds, and ticks of 100 nanoseconds, after the Unix epoch.</summary>
    /// <param name="seconds">The seconds, negative before the epoch.</param>
    /// <param name="ticks">The ticks to add, less than a second either way.</param>
    public static DateTimeOffset FromUnixSeconds(long seconds, long ticks = 0) =>
        FromTicks((((Int128)seconds) * TimeSpan.TicksPerSecond) + ticks + DateTimeOffset.UnixEpoch.Ticks);

    /// <summary>Gets the time some ticks of 100 nanoseconds after the start of 1601, as NTFS counts them.</summary>
    /// <param name="ticks">The ticks.</param>
    public static DateTimeOffset FromWindowsTicks(long ticks) => FromTicks((Int128)ticks + WindowsEpochTicks);

    /// <summary>Gets the time an MS-DOS date and time stand for, taken as UTC. As in Go, a month or day out of range carries over: day 0 is the last day of the month before.</summary>
    /// <param name="date">Years since 1980, month and day.</param>
    /// <param name="time">Hour, minute and half the second.</param>
    public static DateTimeOffset FromMsDos(int date, int time) =>
        new DateTimeOffset(1980 + (date >> 9), 1, 1, 0, 0, 0, TimeSpan.Zero)
            .AddMonths(((date >> 5) & 0xf) - 1)
            .AddDays((date & 0x1f) - 1)
            .AddSeconds(((time >> 11) * 3600) + (((time >> 5) & 0x3f) * 60) + ((time & 0x1f) * 2));

    private static DateTimeOffset FromTicks(Int128 ticks) =>
        new((long)Int128.Clamp(ticks, DateTimeOffset.MinValue.Ticks, DateTimeOffset.MaxValue.Ticks), TimeSpan.Zero);
}
