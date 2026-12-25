using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>_group_by_impl(keys)</c>, behind builtin.jq's <c>group_by</c>: an array in groups of equal keys.
/// </summary>
internal sealed class JqGroupByImplBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "_group_by_impl";

    /// <inheritdoc/>
    public override int Arity => 1;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation) => JqSorting.Group(input, arguments[0], cancellation);
}
