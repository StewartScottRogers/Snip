using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>keys</c>: an object's keys sorted by their UTF-8 bytes, or an array's indices.
/// </summary>
internal sealed class JqKeysBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "keys";

    /// <inheritdoc/>
    public override int Arity => 0;

    /// <summary>
    /// Gets an array's indices, 0 up; any value but an array or object has no keys.
    /// </summary>
    public static JqArray Indices(JqValue input) => input is JqArray array
        ? new JqArray(Enumerable.Range(0, array.Elements.Count).Select(index => (JqValue)new JqNumber(index)))
        : throw JqTypeErrors.For(input, "has no keys");

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation) => input is JqObject value
        ? SortedKeys(value, cancellation)
        : Indices(input);

    private static JqArray SortedKeys(JqObject value, CancellationToken cancellation)
    {
        JqArray keys = new(value.Keys.Select(key => (JqValue)new JqString(key)));
        return JqSorting.Sort(keys, keys, cancellation);
    }
}
