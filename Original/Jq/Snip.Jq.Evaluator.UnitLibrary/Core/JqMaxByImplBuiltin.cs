using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>_max_by_impl(keys)</c>, behind builtin.jq's <c>max_by</c>: the value with the greatest key.
/// </summary>
internal sealed class JqMaxByImplBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "_max_by_impl";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => JqSorting.Extreme(input, arguments[0], least: false);
}
