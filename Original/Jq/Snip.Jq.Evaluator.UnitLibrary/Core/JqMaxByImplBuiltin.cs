using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>_max_by_impl(keys)</c>, behind builtin.jq's <c>max_by</c>: the value with the greatest key.
/// </summary>
internal sealed class JqMaxByImplBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "_max_by_impl";

    /// <inheritdoc/>
    public override int Arity => 1;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation) => JqSorting.Extreme(input, arguments[0], least: false, cancellation);
}
