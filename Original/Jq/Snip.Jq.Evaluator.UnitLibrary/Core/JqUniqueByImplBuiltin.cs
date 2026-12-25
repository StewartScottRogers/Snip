using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>_unique_by_impl(keys)</c>, behind builtin.jq's <c>unique_by</c>: the first value of each key, in key order.
/// </summary>
internal sealed class JqUniqueByImplBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "_unique_by_impl";

    /// <inheritdoc/>
    public override int Arity => 1;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation) => JqSorting.Unique(input, arguments[0], cancellation);
}
