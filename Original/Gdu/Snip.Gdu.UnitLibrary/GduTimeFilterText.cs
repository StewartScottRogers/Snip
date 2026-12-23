using System.Globalization;
using Snip.Gdu.Options;

namespace Snip.Gdu;

/// <summary>What gdu's footer says about the time filter in force (<c>FormatForDisplay</c>), measured from the pinned binary.</summary>
internal static class GduTimeFilterText
{
    /// <summary>The text, with a space before it; empty without a bound.</summary>
    /// <param name="filter">The filter.</param>
    /// <param name="zone">The local time zone.</param>
    public static string Format(GduTimeFilter filter, TimeZoneInfo zone) => filter.IsEmpty
        ? string.Empty
        : " Filtered by: time=mtime; " + string.Join("; ", [
            .. filter.Since.Select(bound => "since=" + BoundText(bound, zone)),
            .. filter.Until.Select(bound => "until=" + BoundText(bound, zone))]);

    private static string BoundText(GduTimeBound bound, TimeZoneInfo zone) => bound.Instant is DateTimeOffset instant
        ? InstantText(TimeZoneInfo.ConvertTime(instant, zone))
        : bound.Date!.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " (date-only)";

    // Go's RFC3339 writes Z for an offset of zero.
    private static string InstantText(DateTimeOffset local) =>
        local.ToString(local.Offset == TimeSpan.Zero ? "yyyy-MM-dd'T'HH:mm:ss'Z'" : "yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
}
