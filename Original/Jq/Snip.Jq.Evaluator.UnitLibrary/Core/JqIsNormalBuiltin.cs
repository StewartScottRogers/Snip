using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>isnormal</c>: whether the input is a number that is normal (not zero, subnormal, infinite or not-a-number); <c>false</c> for any other value.
/// </summary>
internal sealed class JqIsNormalBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "isnormal";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => input is JqNumber number && double.IsNormal(number.Value) ? JqValue.True : JqValue.False;
}
