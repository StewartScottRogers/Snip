using Snip.Jq.Evaluator.Catalogue;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// Registers jq-1.8.2's date builtins in a catalogue: the C functions <c>now</c>, <c>mktime</c>, <c>gmtime</c>,
/// <c>localtime</c>, <c>strftime/1</c>, <c>strflocaltime/1</c> and <c>strptime/1</c>, and builtin.jq's
/// <c>todateiso8601</c>, <c>fromdateiso8601</c>, <c>todate</c> and <c>fromdate</c>, which take no closure argument
/// and so behave the same written in C#. jq-1.8.2 no longer defines <c>date</c>, <c>dateadd</c> or <c>datesub</c>,
/// so neither does this. The C functions answer as the Windows C runtime the pinned binary was measured on does
/// (ADR-0152).
/// </summary>
public static class JqDateBuiltins
{
    /// <summary>
    /// Adds the date builtins to a catalogue.
    /// </summary>
    /// <param name="catalogue">The catalogue to fill.</param>
    /// <param name="clock">The clock <c>now</c> reads, and the local time zone (<see cref="TimeProvider.LocalTimeZone"/>)
    /// <c>localtime</c>, <c>strflocaltime</c>, <c>%s</c>, <c>%z</c> and <c>%Z</c> use.</param>
    public static void Register(JqBuiltinCatalogue catalogue, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(clock);
        JqTimeConversions conversions = new(clock.LocalTimeZone);
        IJqBuiltin[] builtins =
        [
            new JqNowBuiltin(clock), new JqMktimeBuiltin(), new JqGmtimeBuiltin(), new JqLocaltimeBuiltin(conversions),
            new JqStrftimeBuiltin(conversions), new JqStrflocaltimeBuiltin(conversions), new JqStrptimeBuiltin(conversions),
            new JqTodateIso8601Builtin(conversions), new JqFromdateIso8601Builtin(conversions),
            new JqTodateBuiltin(conversions), new JqFromdateBuiltin(conversions),
        ];
        foreach (IJqBuiltin builtin in builtins)
        {
            catalogue.Register(builtin);
        }
    }
}
