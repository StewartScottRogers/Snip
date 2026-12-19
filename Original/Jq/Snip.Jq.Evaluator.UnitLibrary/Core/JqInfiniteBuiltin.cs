using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>infinite</c>: positive infinity, whatever the input.
/// </summary>
internal sealed class JqInfiniteBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "infinite";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => new JqNumber(double.PositiveInfinity);
}
