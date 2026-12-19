using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>_group_by_impl(keys)</c>, behind builtin.jq's <c>group_by</c>: an array in groups of equal keys.
/// </summary>
internal sealed class JqGroupByImplBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "_group_by_impl";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => JqSorting.Group(input, arguments[0]);
}
