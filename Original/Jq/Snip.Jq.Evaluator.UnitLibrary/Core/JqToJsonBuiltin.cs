using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>tojson</c>: the input as compact JSON text.
/// </summary>
internal sealed class JqToJsonBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "tojson";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => new JqString(JqValueText.ToJson(input));
}
