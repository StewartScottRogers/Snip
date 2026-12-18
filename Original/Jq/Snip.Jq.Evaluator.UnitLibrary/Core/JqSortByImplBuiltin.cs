using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>_sort_by_impl(keys)</c>, behind builtin.jq's <c>sort_by</c>: an array ordered by a parallel array of keys.
/// </summary>
internal sealed class JqSortByImplBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "_sort_by_impl";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => JqSorting.Sort(input, arguments[0]);
}
