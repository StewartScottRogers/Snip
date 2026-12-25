using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>sort</c>: an array in jq's order.
/// </summary>
internal sealed class JqSortBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "sort";

    /// <inheritdoc/>
    public override int Arity => 0;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation) => input is JqArray
        ? JqSorting.Sort(input, input, cancellation)
        : throw JqTypeErrors.For(input, "cannot be sorted, as it is not an array");
}
