using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>_min_by_impl(keys)</c>, behind builtin.jq's <c>min_by</c>: the value with the least key.
/// </summary>
internal sealed class JqMinByImplBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "_min_by_impl";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => JqSorting.Extreme(input, arguments[0], least: true);
}
