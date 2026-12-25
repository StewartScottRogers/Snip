using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>explode</c>: a string as the array of its code points.
/// </summary>
internal sealed class JqExplodeBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "explode";

    /// <inheritdoc/>
    public override int Arity => 0;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation) => input is JqString text
        ? new JqArray(text.Value.EnumerateRunes().Select(rune =>
        {
            cancellation.ThrowIfCancellationRequested();
            return (JqValue)new JqNumber(rune.Value);
        }))
        : throw new JqError("explode input must be a string");
}
