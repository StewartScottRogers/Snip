using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>min</c>: an array's least value, the first of equals; <c>null</c> for an empty array.
/// </summary>
internal sealed class JqMinBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "min";

    /// <inheritdoc/>
    public override int Arity => 0;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation) => JqSorting.Extreme(input, input, least: true, cancellation);
}
