using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>tostring</c>: a string as it is, any other value as compact JSON text.
/// </summary>
internal sealed class JqToStringBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "tostring";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => input is JqString ? input : new JqString(JqValueText.ToJson(input));
}
