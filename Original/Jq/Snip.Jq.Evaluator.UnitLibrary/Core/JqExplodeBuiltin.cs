using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>explode</c>: a string as the array of its code points.
/// </summary>
internal sealed class JqExplodeBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "explode";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => input is JqString text
        ? new JqArray(text.Value.EnumerateRunes().Select(rune => (JqValue)new JqNumber(rune.Value)))
        : throw new JqError("explode input must be a string");
}
