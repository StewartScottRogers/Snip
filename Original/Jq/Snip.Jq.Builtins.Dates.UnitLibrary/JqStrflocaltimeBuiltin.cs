using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// jq's <c>strflocaltime/1</c>: formats broken-down local time, or seconds since the epoch through
/// <c>localtime</c>. The fields first go through <c>mktime</c>, which normalises them and finds the day of the week,
/// the day of the year and daylight saving time, or, where the runtime cannot, leaves them as they were.
/// </summary>
/// <param name="conversions">The local time zone's conversions.</param>
internal sealed class JqStrflocaltimeBuiltin(JqTimeConversions conversions) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "strflocaltime";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        JqValue fields = input is JqNumber number
            ? JqLocaltimeBuiltin.LocalTime(conversions, number.Value).ToJq(number.Value)
            : input;
        if (fields is not JqArray array)
        {
            throw new JqError("strflocaltime/1 requires parsed datetime inputs");
        }

        if (arguments[0] is not JqString format)
        {
            throw new JqError("strflocaltime/1 requires a string format");
        }

        if (!JqTimeArray.TryRead(array, out JqBrokenDownTime? time))
        {
            throw new JqError("strflocaltime/1 requires parsed datetime inputs");
        }

        conversions.TryNormaliseLocal(time);
        string? formatted = JqStrftime.Format(time, format.Value, conversions.Zone);
        return formatted is null ? throw new JqError("strflocaltime/1: unknown system failure") : new JqString(formatted);
    }
}
