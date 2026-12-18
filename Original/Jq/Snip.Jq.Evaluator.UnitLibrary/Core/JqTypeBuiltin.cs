using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>type</c>: the name of the input's kind, <c>null</c>, <c>boolean</c>, <c>number</c>, <c>string</c>, <c>array</c> or <c>object</c>.
/// </summary>
internal sealed class JqTypeBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "type";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => new JqString(JqValueText.KindName(input));
}
