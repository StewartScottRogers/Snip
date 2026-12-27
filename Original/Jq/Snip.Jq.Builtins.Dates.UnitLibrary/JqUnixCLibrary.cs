using System.Diagnostics.CodeAnalysis;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// What glibc and Apple's Libc have in common under jq's date builtins: any second whose year fits
/// <c>tm_year</c>, and fields that go through <c>timegm</c> or <c>mktime</c>, which normalise them, before
/// <c>strftime</c> sees them.
/// </summary>
/// <param name="zone">The time zone local time is in, as .NET gives it.</param>
/// <param name="localZone">The same as the C library has it, or <see langword="null"/> to answer from <paramref name="zone"/>.</param>
/// <param name="universalZoneName">The name <c>timegm</c> gives UTC, which <c>%Z</c> writes.</param>
/// <param name="earliestMadeSecond">The earliest second <c>timegm</c> and <c>mktime</c> make from fields, read as UTC.</param>
internal abstract class JqUnixCLibrary(TimeZoneInfo zone, JqUnixZone? localZone, string universalZoneName, long earliestMadeSecond) : JqCLibrary(zone)
{
    /// <summary>The first second whose year fits <c>tm_year</c>, an <see cref="int"/>: -2147481748-01-01T00:00:00Z.</summary>
    public const long EarliestSecond = -67_768_040_609_740_800;

    /// <summary>The last second whose year fits <c>tm_year</c>: 2147485547-12-31T23:59:59Z.</summary>
    public const long LatestSecond = 67_768_036_191_676_799;

    /// <summary>Gets the zone local time is in.</summary>
    public JqUnixZone LocalZone { get; } = localZone ?? new JqDotNetZone(zone);

    /// <summary>Gets the name <c>%Z</c> writes for UTC fields <c>timegm</c> could not normalise.</summary>
    protected abstract string UnmadeUniversalZoneName { get; }

    /// <inheritdoc/>
    public override string NumericInputsMessage(string function) => $"{function}() requires numeric inputs";

    /// <inheritdoc/>
    public override bool TryUniversal(double seconds, [NotNullWhen(true)] out JqBrokenDownTime? time)
    {
        time = WholeSeconds(seconds) is { } whole ? Universal(whole) : null;
        return time is not null;
    }

    /// <inheritdoc/>
    public override bool TryLocal(double seconds, [NotNullWhen(true)] out JqBrokenDownTime? time)
    {
        time = WholeSeconds(seconds) is { } whole ? Local(whole) : null;
        return time is not null;
    }

    /// <inheritdoc/>
    public override long MakeUniversal(JqBrokenDownTime time)
    {
        ArgumentNullException.ThrowIfNull(time);
        long seconds = time.ToSeconds();
        return CanMake(seconds) ? seconds : -1;
    }

    /// <inheritdoc/>
    public override string? FormatUniversal(JqBrokenDownTime time, string format)
    {
        ArgumentNullException.ThrowIfNull(time);
        long seconds = time.ToSeconds();
        if (CanMake(seconds))
        {
            time.CopyFieldsFrom(Universal(seconds));
        }
        else
        {
            time.ZoneName = UnmadeUniversalZoneName;
        }

        return Format(time, format, universal: true);
    }

    /// <inheritdoc/>
    public override string? FormatLocal(JqBrokenDownTime time, string format)
    {
        ArgumentNullException.ThrowIfNull(time);
        if (MakeLocal(time, daylightSaving: null) is { } seconds && Local(seconds) is { } normalised)
        {
            time.CopyFieldsFrom(normalised);
        }
        else
        {
            SetZoneOfUnmadeLocalTime(time);
        }

        return Format(time, format, universal: false);
    }

    /// <summary>Sets what <c>%Z</c> and <c>%z</c> write for local fields <c>mktime</c> could not make: nothing.</summary>
    /// <param name="time">The fields.</param>
    protected virtual void SetZoneOfUnmadeLocalTime(JqBrokenDownTime time) => time.IsZoneKnown = false;

    /// <summary>Formats fields already normalised, as the library's <c>strftime</c> does.</summary>
    /// <param name="time">The fields.</param>
    /// <param name="format">The format.</param>
    /// <param name="universal">Whether the fields are UTC, from <c>timegm</c>.</param>
    /// <returns>The text, or <see langword="null"/> on failure.</returns>
    protected abstract string? Format(JqBrokenDownTime time, string format, bool universal);

    /// <summary>Gets the seconds local fields name, as the library's <c>mktime</c> finds them.</summary>
    /// <param name="time">The fields.</param>
    /// <param name="daylightSaving"><c>tm_isdst</c>: whether the fields are daylight saving time, or <see langword="null"/> to find out.</param>
    /// <returns>The seconds, or <see langword="null"/> when the library fails.</returns>
    protected abstract long? MakeLocal(JqBrokenDownTime time, bool? daylightSaving);

    /// <summary>Gets whether <c>timegm</c> and <c>mktime</c> accept fields that read as UTC name a second.</summary>
    /// <param name="seconds">The second.</param>
    /// <returns>Whether they do.</returns>
    protected bool CanMake(long seconds) => seconds >= earliestMadeSecond && seconds <= LatestSecond;

    /// <summary>Gets whether a second's year fits <c>tm_year</c>.</summary>
    /// <param name="seconds">The second.</param>
    /// <returns>Whether it does.</returns>
    protected static bool IsRepresentable(long seconds) => seconds is >= EarliestSecond and <= LatestSecond;

    /// <summary>Gets the zone's offset at a second.</summary>
    /// <param name="seconds">The second.</param>
    /// <returns>The offset's seconds and whether it is daylight saving time.</returns>
    protected (long Seconds, bool IsDaylightSaving) OffsetAt(long seconds)
    {
        JqZoneMoment moment = LocalZone.At(seconds);
        return (moment.OffsetSeconds, moment.IsDaylightSaving);
    }

    /// <summary>Truncates a number toward zero to a second whose year fits, or to nothing, as for NaN.</summary>
    private static long? WholeSeconds(double seconds)
    {
        return Math.Abs(seconds) < long.MaxValue && IsRepresentable((long)seconds) ? (long)seconds : null;
    }

    /// <summary>Converts a second to UTC fields.</summary>
    /// <param name="seconds">The second, whose year fits <c>tm_year</c>.</param>
    /// <returns>The fields.</returns>
    protected JqBrokenDownTime Universal(long seconds)
    {
        JqBrokenDownTime time = JqBrokenDownTime.FromSeconds(seconds);
        time.ZoneName = universalZoneName;
        return time;
    }

    /// <summary>Converts a second to local fields.</summary>
    /// <param name="seconds">The second.</param>
    /// <returns>The fields, or <see langword="null"/> when their year does not fit <c>tm_year</c>.</returns>
    protected JqBrokenDownTime? Local(long seconds)
    {
        (long offset, bool isDaylightSaving, string name) = LocalZone.At(seconds);
        if (!IsRepresentable(seconds + offset))
        {
            return null;
        }

        JqBrokenDownTime time = JqBrokenDownTime.FromSeconds(seconds + offset);
        time.IsDaylightSaving = isDaylightSaving;
        time.UtcOffset = TimeSpan.FromSeconds(offset);
        time.ZoneName = name;
        return time;
    }
}
