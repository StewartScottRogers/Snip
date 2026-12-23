using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// jq's <c>localtime</c>: seconds since the epoch to jq's broken-down time array in the local time zone, the
/// fraction of the number added to the seconds.
/// </summary>
/// <param name="library">The C library that converts.</param>
internal sealed class JqLocaltimeBuiltin(JqCLibrary library) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "localtime";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        if (input is not JqNumber number)
        {
            throw new JqError(library.NumericInputsMessage(Name));
        }

        return LocalTime(library, number.Value).ToJq(number.Value);
    }

    /// <summary>Gets the local broken-down time of seconds, or raises jq's error when the runtime cannot convert them.</summary>
    /// <param name="library">The local time zone's conversions.</param>
    /// <param name="seconds">The seconds since the epoch.</param>
    /// <returns>The fields.</returns>
    public static JqBrokenDownTime LocalTime(JqCLibrary library, double seconds)
    {
        return library.TryLocal(seconds, out JqBrokenDownTime? time) ? time : throw JqDateErrors.CannotConvertSeconds();
    }
}
