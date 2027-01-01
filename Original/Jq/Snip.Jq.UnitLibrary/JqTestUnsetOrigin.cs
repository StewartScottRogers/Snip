using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq;

/// <summary>
/// <c>get_jq_origin</c> or <c>get_prog_origin</c> in a <c>--run-tests</c> program: jq's tests set neither, so the
/// builtin gives no result.
/// </summary>
/// <param name="name">The builtin's name.</param>
internal sealed class JqTestUnsetOrigin(string name) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    /// <exception cref="JqError">Always.</exception>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => throw new JqError($"{name} is not set");
}
