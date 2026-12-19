using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// jq's <c>strftime/1</c>: formats broken-down UTC time, or seconds since the epoch through <c>gmtime</c>. The fields
/// go to <c>strftime</c> as they are, unnormalised.
/// </summary>
/// <param name="conversions">The local time zone, which <c>%z</c> and <c>%Z</c> name on the pinned runtime.</param>
internal sealed class JqStrftimeBuiltin(JqTimeConversions conversions) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "strftime";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => Format(conversions, input, arguments[0]);

    /// <summary>Formats a time value as <c>strftime/1</c> does.</summary>
    /// <param name="conversions">The local time zone.</param>
    /// <param name="input">Broken-down time or seconds.</param>
    /// <param name="format">The format.</param>
    /// <returns>The text.</returns>
    public static JqString Format(JqTimeConversions conversions, JqValue input, JqValue format)
    {
        JqValue fields = input is JqNumber number ? JqGmtimeBuiltin.UniversalTime(number.Value).ToJq(number.Value) : input;
        if (fields is not JqArray array)
        {
            throw new JqError("strftime/1 requires parsed datetime inputs");
        }

        if (format is not JqString text)
        {
            throw new JqError("strftime/1 requires a string format");
        }

        if (!JqTimeArray.TryRead(array, out JqBrokenDownTime? time))
        {
            throw new JqError("strftime/1 requires parsed datetime inputs");
        }

        string? formatted = JqStrftime.Format(time, text.Value, conversions.Zone);
        return formatted is null ? throw new JqError("strftime/1: unknown system failure") : new JqString(formatted);
    }
}
