using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// jq's <c>mktime</c>: broken-down UTC time to seconds since the epoch, through <c>_mkgmtime</c> on the pinned
/// Windows binary, whose failure value -1 jq reports as an invalid representation and whose -2 (a genuine
/// 1969-12-31T23:59:58Z) jq mistakes for "not supported".
/// </summary>
internal sealed class JqMktimeBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "mktime";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        if (input is not JqArray array)
        {
            throw new JqError("mktime requires array inputs");
        }

        if (!JqTimeArray.TryRead(array, out JqBrokenDownTime? time))
        {
            throw new JqError("mktime requires parsed datetime inputs");
        }

        return MakeTime(time);
    }

    /// <summary>Gets the seconds broken-down UTC fields name, or raises jq's errors for the runtime's failures.</summary>
    /// <param name="time">The fields.</param>
    /// <returns>The seconds.</returns>
    public static JqNumber MakeTime(JqBrokenDownTime time) => JqTimeConversions.MakeUniversal(time) switch
    {
        -1 => throw new JqError("invalid gmtime representation"),
        -2 => throw new JqError("mktime not supported on this platform"),
        long seconds => new JqNumber(seconds),
    };
}
