using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// jq's <c>mktime</c>: broken-down UTC time to seconds since the epoch, through the C library's <c>timegm</c> or, on
/// Windows, <c>_mkgmtime</c>. jq reports the failure value -1 as an invalid representation, so also a genuine
/// 1969-12-31T23:59:59Z, and mistakes -2 (1969-12-31T23:59:58Z) for "not supported".
/// </summary>
/// <param name="library">The C library that makes the seconds.</param>
internal sealed class JqMktimeBuiltin(JqCLibrary library) : IJqBuiltin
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

        return MakeTime(library, time);
    }

    /// <summary>Gets the seconds broken-down UTC fields name, or raises jq's errors for the runtime's failures.</summary>
    /// <param name="library">The C library that makes the seconds.</param>
    /// <param name="time">The fields.</param>
    /// <returns>The seconds.</returns>
    public static JqNumber MakeTime(JqCLibrary library, JqBrokenDownTime time) => library.MakeUniversal(time) switch
    {
        -1 => throw new JqError("invalid gmtime representation"),
        -2 => throw new JqError("mktime not supported on this platform"),
        long seconds => new JqNumber(seconds),
    };
}
