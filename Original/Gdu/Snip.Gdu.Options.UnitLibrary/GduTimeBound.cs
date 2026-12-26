namespace Snip.Gdu.Options;

/// <summary>
/// One bound of gdu's time filter: an instant (an RFC3339 value, or now less a duration), or a
/// date (<c>YYYY-MM-DD</c>) compared by whole local days.
/// </summary>
/// <param name="Instant">The instant, or null for a date.</param>
/// <param name="Date">The date, or null for an instant.</param>
public sealed record GduTimeBound(DateTimeOffset? Instant, DateOnly? Date);
