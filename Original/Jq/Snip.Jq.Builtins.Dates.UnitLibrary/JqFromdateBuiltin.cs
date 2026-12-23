using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>builtin.jq's <c>def fromdate: fromdateiso8601;</c>.</summary>
/// <param name="library">The C library whose <c>strptime</c> answers.</param>
internal sealed class JqFromdateBuiltin(JqCLibrary library) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "fromdate";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => JqFromdateIso8601Builtin.FromIso8601(library, input);
}
