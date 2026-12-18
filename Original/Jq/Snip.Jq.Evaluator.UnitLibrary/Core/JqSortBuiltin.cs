using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>sort</c>: an array in jq's order.
/// </summary>
internal sealed class JqSortBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "sort";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => input is JqArray
        ? JqSorting.Sort(input, input)
        : throw JqTypeErrors.For(input, "cannot be sorted, as it is not an array");
}
