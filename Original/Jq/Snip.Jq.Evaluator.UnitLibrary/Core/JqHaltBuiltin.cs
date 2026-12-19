using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>halt</c>: stops the program with exit code 0 and no message.
/// </summary>
internal sealed class JqHaltBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "halt";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => throw new JqHalt(0, JqValue.Null);
}
