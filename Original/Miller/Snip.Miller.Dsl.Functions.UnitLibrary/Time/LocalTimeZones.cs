namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// Finds the zone a local-time function works in, as Miller 6.24.0 does: a zone argument through Go's
/// <c>time.LoadLocation</c> (<c>""</c> and <c>UTC</c> are UTC, <c>Local</c> the local zone), and otherwise
/// the <c>TZ</c> value, which formatting and parsing read differently.
/// </summary>
internal static class LocalTimeZones
{
    /// <summary>
    /// Gives the local zone the formatting functions use (Go's <c>time.Local</c>): the host's own zone
    /// when <c>TZ</c> is unset or <c>Local</c>, UTC when it is empty, else the zone it names, one leading <c>:</c> dropped.
    /// </summary>
    /// <param name="context">The function context.</param>
    /// <returns>The zone, or <see langword="null"/> when <c>TZ</c> names no zone.</returns>
    public static MillerTimeZone? ForFormatting(MillerFunctionContext context)
    {
        string? tz = context.TzEnvironmentValue;
        if (tz is null or "Local" or ":Local")
        {
            TimeZoneInfo local = context.TimeProvider.LocalTimeZone;
            return WithAbbreviations(context, local, local.Id);
        }

        return Find(context, tz.StartsWith(':') ? tz[1..] : tz);
    }

    /// <summary>
    /// Gives the zone the parsing functions use without a zone argument: UTC when <c>TZ</c> is unset or
    /// empty, else the zone <c>TZ</c> names as it stands.
    /// </summary>
    /// <param name="context">The function context.</param>
    /// <returns>The zone, or <see langword="null"/> when <c>TZ</c> names no zone.</returns>
    public static MillerTimeZone? ForParsing(MillerFunctionContext context)
    {
        string? tz = context.TzEnvironmentValue;
        return string.IsNullOrEmpty(tz) ? MillerTimeZone.Utc : Named(context, tz);
    }

    /// <summary>Gives the zone a formatting function's zone argument names; an empty value is UTC.</summary>
    /// <param name="context">The function context.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The zone, or <see langword="null"/> when the argument is not a string or names no zone.</returns>
    public static MillerTimeZone? FromArgument(MillerFunctionContext context, MillerValue argument) =>
        argument.Kind is MillerValueKind.String or MillerValueKind.Empty ? Named(context, argument.OutputText) : null;

    /// <summary>Gives the zone a parsing function's zone argument names; there an empty value is an error.</summary>
    /// <param name="context">The function context.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The zone, or <see langword="null"/> when the argument is not a non-empty string or names no zone.</returns>
    public static MillerTimeZone? FromParsingArgument(MillerFunctionContext context, MillerValue argument) =>
        argument.Kind == MillerValueKind.String ? Named(context, argument.OutputText) : null;

    /// <summary>Gives the zone <paramref name="name"/> names, as Go's <c>time.LoadLocation</c> does.</summary>
    /// <param name="context">The function context.</param>
    /// <param name="name">The zone name.</param>
    /// <returns>The zone, or <see langword="null"/> when there is no such zone.</returns>
    public static MillerTimeZone? Named(MillerFunctionContext context, string name) =>
        name == "Local" ? ForFormatting(context) : Find(context, name);

    private static MillerTimeZone? Find(MillerFunctionContext context, string name)
    {
        if (name.Length == 0 || name == "UTC")
        {
            return MillerTimeZone.Utc;
        }

        if (context.TimeZones.FindDatabaseZone(name) is { } databaseZone)
        {
            return new MillerTimeZone(databaseZone);
        }

        TimeZoneInfo? zone = context.TimeZones.FindTimeZone(name);
        return zone is null ? null : WithAbbreviations(context, zone, name);
    }

    private static MillerTimeZone WithAbbreviations(MillerFunctionContext context, TimeZoneInfo zone, string name) =>
        new(zone, (epochSeconds, offsetSeconds) => context.TimeZones.FindAbbreviation(name, epochSeconds, offsetSeconds));
}
