using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>bsearch(target)</c>: in an array taken to be sorted, the index of the target, or <c>-1 - i</c> where i is
/// the index it would be inserted at.
/// </summary>
internal sealed class JqBsearchBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "bsearch";

    /// <inheritdoc/>
    public override int Arity => 1;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation)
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
            int order = JqValueOrder.Compare(arguments[0], array.Elements[middle], cancellation);
            if (order == 0)
            {
                return new JqNumber(middle);
            }

            (start, end) = order < 0 ? (start, middle) : (middle + 1, end);
        }

        return new JqNumber(-1 - start);
    }
}
