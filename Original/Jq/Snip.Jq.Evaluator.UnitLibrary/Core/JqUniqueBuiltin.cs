using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>unique</c>: an array sorted, with each value once.
/// </summary>
internal sealed class JqUniqueBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "unique";

    /// <inheritdoc/>
    public override int Arity => 0;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation) => input is JqArray
        ? JqSorting.Unique(input, input, cancellation)
        : throw JqTypeErrors.For(input, "cannot be sorted, as it is not an array");
}
