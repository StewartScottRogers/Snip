using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>_negate</c>, the function behind unary minus: a number negated.
/// </summary>
internal sealed class JqNegateBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "_negate";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => JqArithmetic.Negate(input);
}
