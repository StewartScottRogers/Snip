using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// jq's <c>gmtime</c>: seconds since the epoch to jq's broken-down UTC time array, the fraction of the number added
/// to the seconds.
/// </summary>
internal sealed class JqGmtimeBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "gmtime";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        if (input is not JqNumber number)
        {
            throw new JqError("gmtime requires numeric inputs");
        }

        return UniversalTime(number.Value).ToJq(number.Value);
    }

    /// <summary>Gets the broken-down UTC time of seconds, or raises jq's error when the runtime cannot convert them.</summary>
    /// <param name="seconds">The seconds since the epoch.</param>
    /// <returns>The fields.</returns>
    public static JqBrokenDownTime UniversalTime(double seconds)
    {
        return JqTimeConversions.TryUniversal(seconds, out JqBrokenDownTime? time) ? time : throw JqDateErrors.CannotConvertSeconds();
    }
}
