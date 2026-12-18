using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>toboolean</c>: a boolean as it is, or the string <c>"true"</c> or <c>"false"</c> as that boolean; anything
/// else is an error.
/// </summary>
internal sealed class JqToBooleanBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "toboolean";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => input switch
    {
        JqBoolean => input,
        JqString { Value: "true" } => JqValue.True,
        JqString { Value: "false" } => JqValue.False,
        _ => throw JqTypeErrors.For(input, "cannot be parsed as a boolean"),
    };
}
