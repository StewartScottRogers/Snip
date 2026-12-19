using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>max</c>: an array's greatest value, the last of equals; <c>null</c> for an empty array.
/// </summary>
internal sealed class JqMaxBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "max";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => JqSorting.Extreme(input, input, least: false);
}
