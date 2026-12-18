using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>have_decnum</c> and <c>have_literal_numbers</c>: <c>true</c>, whatever the input, since jq-1.8.2's release
/// builds keep number literals' digits (<c>100000000000000000001</c> prints as written).
/// </summary>
/// <param name="name">The name jq calls it by.</param>
internal sealed class JqHaveDecnumBuiltin(string name) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => JqValue.True;
}
