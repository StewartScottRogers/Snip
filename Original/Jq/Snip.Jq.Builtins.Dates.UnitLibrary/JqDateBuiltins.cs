using Snip.Jq.Evaluator.Catalogue;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// Registers jq-1.8.2's date builtins in a catalogue: the C functions <c>now</c>, <c>mktime</c>, <c>gmtime</c>,
/// <c>localtime</c>, <c>strftime/1</c>, <c>strflocaltime/1</c> and <c>strptime/1</c>, and builtin.jq's
/// <c>todateiso8601</c>, <c>fromdateiso8601</c>, <c>todate</c> and <c>fromdate</c>, which take no closure argument
/// and so behave the same written in C#. jq-1.8.2 no longer defines <c>date</c>, <c>dateadd</c> or <c>datesub</c>,
/// so neither does this. The C functions answer as the C library of the platform's
/// own jq release build does (ADR-0152, ADR-0211).
/// </summary>
public static class JqDateBuiltins
{
    /// <summary>
    /// Adds the date builtins to a catalogue.
    /// </summary>
    /// <param name="catalogue">The catalogue to fill.</param>
    /// <param name="clock">The clock <c>now</c> reads, and the local time zone (<see cref="TimeProvider.LocalTimeZone"/>)
    /// <c>localtime</c>, <c>strflocaltime</c>, <c>%s</c>, <c>%z</c> and <c>%Z</c> use.</param>
    /// <param name="platform">The jq release build whose answers to give.</param>
    /// <param name="zoneVariable">The value of <c>TZ</c>, or <see langword="null"/> when it is not set. On Windows it replaces
    /// the clock's zone as the C runtime reads it (ADR-0230).</param>
    /// <param name="zoneSource">Where jq's Linux and macOS builds find the zone <c>TZ</c> names (ADR-0525), or <see langword="null"/>
    /// to use the clock's zone there. Windows reads no zone file.</param>
    /// <param name="timeLocale">The locale <c>LC_TIME</c> is in (<see cref="JqTimeLocale"/>), or <see langword="null"/> for the
    /// C locale. Only the macOS builds answer differently for it.</param>
    public static void Register(
        JqBuiltinCatalogue catalogue, TimeProvider clock, JqDatePlatform platform, string? zoneVariable = null, JqZoneSource? zoneSource = null,
        string? timeLocale = null)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(clock);
        JqCLibrary library = JqCLibrary.For(platform, clock.LocalTimeZone, zoneVariable, zoneSource, timeLocale);
        IJqBuiltin[] builtins =
        [
            new JqNowBuiltin(clock), new JqMktimeBuiltin(library), new JqGmtimeBuiltin(library), new JqLocaltimeBuiltin(library),
            new JqStrftimeBuiltin(library), new JqStrflocaltimeBuiltin(library), new JqStrptimeBuiltin(library),
            new JqTodateIso8601Builtin(library), new JqFromdateIso8601Builtin(library),
            new JqTodateBuiltin(library), new JqFromdateBuiltin(library),
        ];
        foreach (IJqBuiltin builtin in builtins)
        {
            catalogue.Register(builtin);
        }
    }
}
