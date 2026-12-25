using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>_strindices(s)</c> (<c>jv_string_indexes</c>), behind builtin.jq's <c>indices</c>, <c>index</c> and
/// <c>rindex</c> on strings: the code point offset of every occurrence of s in the input, overlapping occurrences
/// included; none for an empty s.
/// </summary>
internal sealed class JqStrIndicesBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "_strindices";

    /// <inheritdoc/>
    public override int Arity => 1;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation)
    {
        string text = input is JqString searched ? searched.Value : throw JqTypeErrors.For(input, "cannot be searched, as it is not a string");
        string wanted = arguments[0] is JqString needle ? needle.Value : throw JqTypeErrors.For(arguments[0], "is not a string");
        return new JqArray([.. Offsets(text, wanted, cancellation)]);
    }

    private static IEnumerable<JqValue> Offsets(string text, string wanted, CancellationToken cancellation)
    {
        int found = wanted.Length == 0 ? -1 : JqTextSearch.IndexOf(text, wanted, 0, cancellation);
        int codePoints = 0;
        int counted = 0;
        while (found >= 0)
        {
            codePoints += CodePoints(text, counted, found);
            counted = found;
            yield return new JqNumber(codePoints);
            found = JqTextSearch.IndexOf(text, wanted, found + 1, cancellation);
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
