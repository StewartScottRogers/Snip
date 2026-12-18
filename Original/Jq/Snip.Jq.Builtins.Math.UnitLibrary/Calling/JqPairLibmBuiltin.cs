using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Math.Calling;

/// <summary>
/// builtin.c's <c>LIBM_DA</c>: a builtin of no arguments that applies a C math function returning a double and
/// storing a second result through a pointer (<c>frexp</c>, <c>modf</c>, <c>lgamma_r</c>) to its input, which must be
/// a number, and gives the two results as an array, the returned one first.
/// </summary>
/// <param name="name">The name jq calls it by.</param>
/// <param name="function">The math function, giving the returned result and the stored one.</param>
internal abstract class JqPairLibmBuiltin(string name, Func<double, (double Returned, double Stored)> function) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        (double returned, double stored) = function(JqNumberArgument.Read(input));
        return new JqArray([new JqNumber(returned), new JqNumber(stored)]);
    }
}
