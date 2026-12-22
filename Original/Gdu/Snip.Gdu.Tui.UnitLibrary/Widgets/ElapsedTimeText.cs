using System.Globalization;

namespace Snip.Gdu.Tui.Widgets;

/// <summary>Writes a time in whole seconds as Go's <c>Duration.String</c> does.</summary>
internal static class ElapsedTimeText
{
    /// <summary>The time to the nearest second: <c>0s</c>, <c>4s</c>, <c>1m0s</c>, <c>2h5m9s</c>.</summary>
    /// <param name="elapsed">The time, not negative.</param>
    public static string Format(TimeSpan elapsed)
    {
        long seconds = (long)Math.Round(elapsed.TotalSeconds, MidpointRounding.AwayFromZero);
        string text = string.Create(CultureInfo.InvariantCulture, $"{seconds % 60}s");
        if (seconds >= 60)
        {
            text = string.Create(CultureInfo.InvariantCulture, $"{seconds / 60 % 60}m{text}");
        }

        return seconds >= 3600 ? string.Create(CultureInfo.InvariantCulture, $"{seconds / 3600}h{text}") : text;
    }
}
