using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings;

/// <summary>
/// jq's <c>split(s)</c> (<c>jv_string_split</c>): the input string cut at every occurrence of s, an empty string
/// giving no parts and an empty s giving one part per code point.
/// </summary>
internal sealed class JqSplitBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "split";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        if (input is not JqString text || arguments[0] is not JqString separator)
        {
            throw new JqError("split input and separator must be strings");
        }

        return new JqArray(Parts(text.Value, separator.Value).Select(part => (JqValue)new JqString(part)));
    }

    private static IEnumerable<string> Parts(string text, string separator)
    {
        if (text.Length == 0)
        {
            return [];
        }

        return separator.Length == 0
            ? text.EnumerateRunes().Select(rune => rune.ToString())
            : text.Split(separator, StringSplitOptions.None);
    }
}
