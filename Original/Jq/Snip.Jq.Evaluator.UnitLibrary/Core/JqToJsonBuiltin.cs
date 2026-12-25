using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>tojson</c>: the input as compact JSON text.
/// </summary>
internal sealed class JqToJsonBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "tojson";

    /// <inheritdoc/>
    public override int Arity => 0;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation) => new JqString(JqValueText.ToJson(input, cancellation));
}
