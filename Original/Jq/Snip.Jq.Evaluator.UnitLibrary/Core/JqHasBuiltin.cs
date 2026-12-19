using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>has(key)</c> (<c>jv_has</c>): whether an object has a string key or an array an index (truncated, never
/// negative); <c>false</c> for <c>null</c>; any other pairing is an error.
/// </summary>
internal sealed class JqHasBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "has";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        return Has(input, arguments[0]) ? JqValue.True : JqValue.False;
    }

    private static bool Has(JqValue input, JqValue key) => (input, key) switch
    {
        (JqObject value, JqString name) => value.TryGetValue(name.Value, out _),
        (JqArray array, JqNumber index) => HasIndex(array, Math.Truncate(index.Value)),
        _ => input.Kind == JqValueKind.Null
            ? false
            : throw new JqError($"Cannot check whether {JqValueText.KindName(input)} has a {JqValueText.KindName(key)} key"),
    };

    private static bool HasIndex(JqArray array, double index) => index >= 0 && index < array.Elements.Count;
}
