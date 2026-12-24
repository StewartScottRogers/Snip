using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// jq's <c>strptime/1</c>: parses text into jq's broken-down time array. Text after the match must start with a
/// blank and is appended to the array as a string.
/// </summary>
/// <param name="library">The C library whose <c>strptime</c> parses.</param>
internal sealed class JqStrptimeBuiltin(JqCLibrary library) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "strptime";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => Parse(library, input, arguments[0]);

    /// <summary>Parses a value as <c>strptime/1</c> does.</summary>
    /// <param name="library">The C library that answers.</param>
    /// <param name="input">The text.</param>
    /// <param name="format">The format.</param>
    /// <returns>The broken-down time array.</returns>
    public static JqArray Parse(JqCLibrary library, JqValue input, JqValue format)
    {
        if (input is not JqString text || format is not JqString pattern)
        {
            throw new JqError("strptime/1 requires string inputs and arguments");
        }

        string date = JqFormatText.UpToNul(text.Value);
        string dateFormat = JqFormatText.UpToNul(pattern.Value);
        (JqBrokenDownTime Time, string Remainder)? parsed = library.Parse(date, dateFormat);
        if (parsed is not { } result)
        {
            throw new JqError($"date \"{date}\" does not match format \"{dateFormat}\"");
        }

        JqArray fields = result.Time.ToJq(0);
        return result.Remainder.Length == 0 ? fields : new JqArray([.. fields.Elements, new JqString(result.Remainder)]);
    }
}
