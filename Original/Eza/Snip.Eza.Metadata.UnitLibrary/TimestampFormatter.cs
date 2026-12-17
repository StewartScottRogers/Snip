namespace Snip.Eza.Metadata;

/// <summary>Writes eza's date columns in a <see cref="TimeStyle"/>, in the local time zone and against the current time of a <see cref="TimeProvider"/>.</summary>
/// <param name="timeProvider">Gives the current time and the local time zone.</param>
public sealed class TimestampFormatter(TimeProvider timeProvider)
{
    /// <summary>
    /// Writes a timestamp: <c>-</c> when the platform gives none, the relative time for
    /// <see cref="TimeStyleKind.Relative"/>, else the style's format for now's year or for another year.
    /// </summary>
    /// <param name="when">The timestamp, or null.</param>
    /// <param name="style">The time style.</param>
    /// <returns>The column text, unpadded.</returns>
    public string Format(DateTimeOffset? when, TimeStyle style)
    {
        ArgumentNullException.ThrowIfNull(style);
        if (when is not DateTimeOffset timestamp)
        {
            return "-";
        }

        DateTimeOffset now = timeProvider.GetUtcNow();
        if (style.Kind == TimeStyleKind.Relative)
        {
            return RelativeTimeFormatter.Format(timestamp, now);
        }

        TimeZoneInfo zone = timeProvider.LocalTimeZone;
        DateTimeOffset local = TimeZoneInfo.ConvertTime(timestamp, zone);
        bool thisYear = local.Year == TimeZoneInfo.ConvertTime(now, zone).Year;
        return (thisYear ? style.ThisYearFormat : style.OtherYearFormat).Format(local);
    }
}
