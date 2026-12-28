namespace Snip.Eza.Metadata.Reading;

/// <summary>A file time as Linux and macOS give it: seconds since 1970 and nanoseconds past them.</summary>
internal static class UnixTimestamp
{
    private const long SecondsPerDay = 86_400;

    // A day inside DateTimeOffset's range, so that no time zone's offset carries a time out of it.
    private static readonly long Earliest = DateTimeOffset.MinValue.ToUnixTimeSeconds() + SecondsPerDay;
    private static readonly long Latest = DateTimeOffset.MaxValue.ToUnixTimeSeconds() - SecondsPerDay;

    /// <summary>
    /// Returns the time, kept to 100 nanoseconds, or null for one in a year no <see cref="DateTimeOffset"/> holds,
    /// which some file systems store.
    /// </summary>
    public static DateTimeOffset? ToTime(long seconds, long nanoseconds) =>
        seconds >= Earliest && seconds <= Latest
            ? DateTimeOffset.FromUnixTimeSeconds(seconds).AddTicks(nanoseconds / 100)
            : null;
}
