using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>isnan</c>: whether the input is a number that is not-a-number; <c>false</c> for any other value.
/// </summary>
internal sealed class JqIsNanBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "isnan";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => input is JqNumber number && double.IsNaN(number.Value) ? JqValue.True : JqValue.False;
}
