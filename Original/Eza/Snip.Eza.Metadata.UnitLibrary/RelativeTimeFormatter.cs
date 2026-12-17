using System.Globalization;

namespace Snip.Eza.Metadata;

/// <summary>
/// Writes eza's <c>relative</c> time style: the elapsed time in its largest whole unit, rounded down, as measured
/// from eza 0.23.5 (a month is 2,628,003 seconds and a year twelve of them, each pinned between two measured bounds); <c>now</c> when the time is not in the past.
/// </summary>
public static class RelativeTimeFormatter
{
    private static readonly (long Seconds, string Unit)[] Units =
    [
        (31_536_036, "year"),
        (2_628_003, "month"),
        (604_800, "week"),
        (86_400, "day"),
        (3_600, "hour"),
        (60, "minute"),
        (1, "second"),
    ];

    /// <summary>Writes the time elapsed between <paramref name="when"/> and <paramref name="now"/>.</summary>
    /// <param name="when">The timestamp.</param>
    /// <param name="now">The current time.</param>
    /// <returns>Such as <c>1 second</c>, <c>3 hours</c>, <c>4 weeks</c>, <c>11 months</c> or <c>now</c>.</returns>
    public static string Format(DateTimeOffset when, DateTimeOffset now)
    {
        long elapsed = (long)Math.Floor((now - when).TotalSeconds);
        foreach ((long seconds, string unit) in Units)
        {
            long count = elapsed / seconds;
            if (count >= 1)
            {
                string plural = count == 1 ? string.Empty : "s";
                return string.Create(CultureInfo.InvariantCulture, $"{count} {unit}{plural}");
            }
        }

        return "now";
    }
}
