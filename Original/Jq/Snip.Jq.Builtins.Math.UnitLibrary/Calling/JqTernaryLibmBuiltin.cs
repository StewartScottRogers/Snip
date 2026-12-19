using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Math.Calling;

/// <summary>
/// builtin.c's <c>LIBM_DDDD</c>: a builtin of three arguments, all numbers, that applies a three-argument C math
/// function to them and ignores its input. The arguments are checked in order.
/// </summary>
/// <param name="name">The name jq calls it by.</param>
/// <param name="function">The math function.</param>
internal abstract class JqTernaryLibmBuiltin(string name, Func<double, double, double, double> function) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int Arity => 3;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        double first = JqNumberArgument.Read(arguments[0]);
        double second = JqNumberArgument.Read(arguments[1]);
        double third = JqNumberArgument.Read(arguments[2]);
        return new JqNumber(function(first, second, third));
    }
}
