using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>_sort_by_impl(keys)</c>, behind builtin.jq's <c>sort_by</c>: an array ordered by a parallel array of keys.
/// </summary>
internal sealed class JqSortByImplBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "_sort_by_impl";

    /// <inheritdoc/>
    public override int Arity => 1;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation) => JqSorting.Sort(input, arguments[0], cancellation);
}
