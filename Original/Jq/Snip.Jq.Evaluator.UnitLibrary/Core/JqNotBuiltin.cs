using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>not</c>: <c>true</c> for <c>null</c> and <c>false</c>, <c>false</c> for every other value.
/// </summary>
internal sealed class JqNotBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "not";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => JqValueOrder.IsTruthy(input) ? JqValue.False : JqValue.True;
}
