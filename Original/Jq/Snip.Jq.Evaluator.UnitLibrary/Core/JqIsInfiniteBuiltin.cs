using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>isinfinite</c>: whether the input is a number that is infinite; <c>false</c> for any other value.
/// </summary>
internal sealed class JqIsInfiniteBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "isinfinite";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => input is JqNumber number && double.IsInfinity(number.Value) ? JqValue.True : JqValue.False;
}
