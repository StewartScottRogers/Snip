using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>bsearch(target)</c>: in an array taken to be sorted, the index of the target, or <c>-1 - i</c> where i is
/// the index it would be inserted at.
/// </summary>
internal sealed class JqBsearchBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "bsearch";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        if (input is not JqArray array)
        {
            throw JqTypeErrors.For(input, "cannot be searched from");
        }

        int start = 0;
        int end = array.Elements.Count;
        while (start < end)
        {
            int middle = start + ((end - start) / 2);
            int order = JqValueOrder.Compare(arguments[0], array.Elements[middle]);
            if (order == 0)
            {
                return new JqNumber(middle);
            }

            (start, end) = order < 0 ? (start, middle) : (middle + 1, end);
        }

        return new JqNumber(-1 - start);
    }
}
