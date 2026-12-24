using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// jq's <c>strftime/1</c>: formats broken-down UTC time, or seconds since the epoch through <c>gmtime</c>.
/// </summary>
/// <param name="library">The C library whose <c>strftime</c> formats.</param>
internal sealed class JqStrftimeBuiltin(JqCLibrary library) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "strftime";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => Format(library, input, arguments[0]);

    /// <summary>Formats a time value as <c>strftime/1</c> does.</summary>
    /// <param name="library">The C library that answers.</param>
    /// <param name="input">Broken-down time or seconds.</param>
    /// <param name="format">The format.</param>
    /// <returns>The text.</returns>
    public static JqString Format(JqCLibrary library, JqValue input, JqValue format)
    {
        JqValue fields = input is JqNumber number ? JqGmtimeBuiltin.UniversalTime(library, number.Value).ToJq(number.Value) : input;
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

        string? formatted = library.FormatUniversal(time, JqFormatText.UpToNul(text.Value));
        return formatted is null ? throw new JqError("strftime/1: unknown system failure") : new JqString(formatted);
    }
}
