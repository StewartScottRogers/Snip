using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>_strindices(s)</c> (<c>jv_string_indexes</c>), behind builtin.jq's <c>indices</c>, <c>index</c> and
/// <c>rindex</c> on strings: the code point offset of every occurrence of s in the input, overlapping occurrences
/// included; none for an empty s.
/// </summary>
internal sealed class JqStrIndicesBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "_strindices";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        string text = input is JqString searched ? searched.Value : throw JqTypeErrors.For(input, "cannot be searched, as it is not a string");
        string wanted = arguments[0] is JqString needle ? needle.Value : throw JqTypeErrors.For(arguments[0], "is not a string");
        return new JqArray([.. Offsets(text, wanted)]);
    }

    private static IEnumerable<JqValue> Offsets(string text, string wanted)
    {
        int found = wanted.Length == 0 ? -1 : text.IndexOf(wanted, StringComparison.Ordinal);
        int codePoints = 0;
        int counted = 0;
        while (found >= 0)
        {
            codePoints += CodePoints(text, counted, found);
            counted = found;
            yield return new JqNumber(codePoints);
            found = text.IndexOf(wanted, found + 1, StringComparison.Ordinal);
        }
    }

    private static int CodePoints(string text, int from, int to)
    {
        int count = 0;
        for (int index = from; index < to; index++)
        {
            count += char.IsLowSurrogate(text[index]) ? 0 : 1;
        }

        return count;
    }
}
