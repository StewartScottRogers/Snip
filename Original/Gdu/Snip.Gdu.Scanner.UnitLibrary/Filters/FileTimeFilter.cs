using System.Globalization;

namespace Snip.Gdu.Scanner.Filters;

/// <summary>gdu's <c>--since</c>, <c>--until</c>, <c>--max-age</c> and <c>--min-age</c>: keeps files whose modification time lies within every bound, each inclusive; directories are kept.</summary>
public sealed class FileTimeFilter : IScanFilter
{
    private static readonly string[] InstantFormats =
    [
        "yyyy'-'MM'-'dd'T'HH':'mm':'ss'Z'",
        "yyyy'-'MM'-'dd'T'HH':'mm':'ss.FFFFFFF'Z'",
        "yyyy'-'MM'-'dd'T'HH':'mm':'sszzz",
        "yyyy'-'MM'-'dd'T'HH':'mm':'ss.FFFFFFFzzz",
    ];

    private readonly List<DateTimeOffset> _earliest = [];
    private readonly List<DateTimeOffset> _latestExclusive = [];
    private readonly List<DateTimeOffset> _latest = [];

    private FileTimeFilter()
    {
    }

    /// <summary>Builds the filter from the four options, as gdu's <c>NewTimeFilter</c> does; an empty value adds no bound.</summary>
    /// <param name="since">The earliest time kept: RFC 3339, or <c>YYYY-MM-DD</c> for the start of that local day.</param>
    /// <param name="until">The latest time kept: RFC 3339, or <c>YYYY-MM-DD</c> for the end of that local day.</param>
    /// <param name="maxAge">The oldest age kept, a <see cref="GduDuration"/>.</param>
    /// <param name="minAge">The youngest age kept, a <see cref="GduDuration"/>.</param>
    /// <param name="now">The time the ages count back from.</param>
    /// <param name="timeZone">The local time zone a <c>YYYY-MM-DD</c> day is read in.</param>
    /// <returns>The filter.</returns>
    /// <exception cref="ScanFilterException">A value is not valid; the message is gdu's.</exception>
    public static FileTimeFilter Create(string since, string until, string maxAge, string minAge, DateTimeOffset now, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(since);
        ArgumentNullException.ThrowIfNull(until);
        ArgumentNullException.ThrowIfNull(maxAge);
        ArgumentNullException.ThrowIfNull(minAge);
        ArgumentNullException.ThrowIfNull(timeZone);
        FileTimeFilter filter = new();
        AddTimeBound("--since", since, timeZone, filter._earliest, filter._earliest, addDay: false);
        AddTimeBound("--until", until, timeZone, filter._latest, filter._latestExclusive, addDay: true);
        AddAgeBound("--max-age", maxAge, now, filter._earliest);
        AddAgeBound("--min-age", minAge, now, filter._latest);
        return filter;
    }

    /// <inheritdoc/>
    public bool IncludesDirectory(ScanEntry directory) => true;

    /// <inheritdoc/>
    public bool IncludesFile(ScanEntry file)
    {
        ArgumentNullException.ThrowIfNull(file);
        DateTimeOffset modified = file.ModificationTime;
        return _earliest.All(bound => modified >= bound)
            && _latest.All(bound => modified <= bound)
            && _latestExclusive.All(bound => modified < bound);
    }

    /// <inheritdoc/>
    public bool FiltersFiles => _earliest.Count + _latest.Count + _latestExclusive.Count > 0;

    private static void AddTimeBound(string option, string value, TimeZoneInfo timeZone, List<DateTimeOffset> instants, List<DateTimeOffset> days, bool addDay)
    {
        if (value.Length == 0)
        {
            return;
        }

        if (DateTimeOffset.TryParseExact(value, InstantFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset instant))
        {
            instants.Add(instant);
            return;
        }

        if (value.Length == 10 && DateTime.TryParseExact(value, "yyyy'-'MM'-'dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime day))
        {
            days.Add(LocalMidnight(addDay ? day.AddDays(1) : day, timeZone));
            return;
        }

        throw Invalid(option, $"invalid time value {IgnoredDirectoryPatternFilter.GoQuote(value)}. Use RFC3339 timestamp or YYYY-MM-DD");
    }

    private static void AddAgeBound(string option, string value, DateTimeOffset now, List<DateTimeOffset> bounds)
    {
        if (value.Length == 0)
        {
            return;
        }

        long nanoseconds;
        try
        {
            nanoseconds = GduDuration.ParseNanoseconds(value);
        }
        catch (FormatException failure)
        {
            throw Invalid(option, failure.Message);
        }

        long ticks = Math.Clamp(now.UtcTicks - (nanoseconds / 100), 0, DateTimeOffset.MaxValue.UtcTicks);
        bounds.Add(new DateTimeOffset(ticks, TimeSpan.Zero));
    }

    private static DateTimeOffset LocalMidnight(DateTime day, TimeZoneInfo timeZone)
    {
        DateTime midnight = DateTime.SpecifyKind(day, DateTimeKind.Unspecified);
        return new DateTimeOffset(midnight, timeZone.GetUtcOffset(midnight));
    }

    private static ScanFilterException Invalid(string option, string reason) =>
        new($"invalid time filter: invalid {option} value: {reason}");
}
