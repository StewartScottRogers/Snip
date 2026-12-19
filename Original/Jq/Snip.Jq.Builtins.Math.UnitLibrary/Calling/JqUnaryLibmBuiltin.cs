using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Math.Calling;

/// <summary>
/// builtin.c's <c>LIBM_DD</c>: a builtin of no arguments that applies a one-argument C math function to its input,
/// which must be a number.
/// </summary>
/// <param name="name">The name jq calls it by.</param>
/// <param name="function">The math function.</param>
internal abstract class JqUnaryLibmBuiltin(string name, Func<double, double> function) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => new JqNumber(function(JqNumberArgument.Read(input)));
}
