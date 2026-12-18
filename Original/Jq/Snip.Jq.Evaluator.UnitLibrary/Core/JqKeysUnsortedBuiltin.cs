using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>keys_unsorted</c>: an object's keys in their order, or an array's indices.
/// </summary>
internal sealed class JqKeysUnsortedBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "keys_unsorted";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => input is JqObject value
        ? new JqArray(value.Keys.Select(key => (JqValue)new JqString(key)))
        : JqKeysBuiltin.Indices(input);
}
