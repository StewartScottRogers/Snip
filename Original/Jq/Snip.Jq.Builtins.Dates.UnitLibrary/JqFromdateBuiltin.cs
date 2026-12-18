using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>builtin.jq's <c>def fromdate: fromdateiso8601;</c>.</summary>
/// <param name="conversions">The local time zone <c>strptime</c> takes.</param>
internal sealed class JqFromdateBuiltin(JqTimeConversions conversions) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "fromdate";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => JqFromdateIso8601Builtin.FromIso8601(conversions, input);
}
