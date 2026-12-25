using Snip.Cancellation;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Math.Calling;

/// <summary>
/// A builtin that calls a Bessel function of any order, whose C function takes a step for every order below: minutes for the largest.
/// Nothing can stop a C function, so a run that can be cancelled asks for a high order on a thread of its own, and leaves that behind
/// when it is cancelled. The thread ends with the function (ADR-0439).
/// </summary>
/// <param name="name">jq's name for it.</param>
/// <param name="function">The C function, of the order and the argument.</param>
internal abstract class JqAnyOrderLibmBuiltin(string name, Func<double, double, double> function) : JqCancellableBuiltin
{
    /// <summary>An order below this takes less than about a millisecond.</summary>
    private const double HighOrder = 50_000;

    /// <inheritdoc/>
    public override string Name => name;

    /// <inheritdoc/>
    public override int Arity => 2;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation)
    {
        double order = JqNumberArgument.Read(arguments[0]);
        double argument = JqNumberArgument.Read(arguments[1]);
        if (double.Abs(order) < HighOrder)
        {
            return new JqNumber(function(order, argument));
        }

        using CancellableCalls calls = new(cancellation);
        return new JqNumber(calls.Call(() => function(order, argument)));
    }
}
