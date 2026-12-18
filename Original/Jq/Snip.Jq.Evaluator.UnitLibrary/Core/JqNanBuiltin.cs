using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>nan</c>: not-a-number, whatever the input.
/// </summary>
internal sealed class JqNanBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "nan";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => new JqNumber(double.NaN);
}
