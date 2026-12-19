using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Math.Calling;

/// <summary>
/// builtin.c's <c>LIBM_DDD</c>: a builtin of two arguments, both numbers, that applies a two-argument C math function
/// to them and ignores its input. The first argument is checked first.
/// </summary>
/// <param name="name">The name jq calls it by.</param>
/// <param name="function">The math function.</param>
internal abstract class JqBinaryLibmBuiltin(string name, Func<double, double, double> function) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int Arity => 2;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        double first = JqNumberArgument.Read(arguments[0]);
        double second = JqNumberArgument.Read(arguments[1]);
        return new JqNumber(function(first, second));
    }
}
