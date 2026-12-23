using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// jq's <c>gmtime</c>: seconds since the epoch to jq's broken-down UTC time array, the fraction of the number added
/// to the seconds.
/// </summary>
/// <param name="library">The C library whose <c>gmtime</c> converts.</param>
internal sealed class JqGmtimeBuiltin(JqCLibrary library) : IJqBuiltin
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
            throw new JqError(library.NumericInputsMessage(Name));
        }

        return UniversalTime(library, number.Value).ToJq(number.Value);
    }

    /// <summary>Gets the broken-down UTC time of seconds, or raises jq's error when the runtime cannot convert them.</summary>
    /// <param name="library">The C library whose <c>gmtime</c> converts.</param>
    /// <param name="seconds">The seconds since the epoch.</param>
    /// <returns>The fields.</returns>
    public static JqBrokenDownTime UniversalTime(JqCLibrary library, double seconds)
    {
        return library.TryUniversal(seconds, out JqBrokenDownTime? time) ? time : throw JqDateErrors.CannotConvertSeconds();
    }
}
