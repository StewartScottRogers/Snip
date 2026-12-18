using System.Text;
using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>abs</c>, builtin.jq's <c>def abs: if . &lt; 0 then - . else . end;</c>: a value that sorts below 0
/// (<c>null</c>, a boolean, a negative number or not a number) negated, anything else as it is. A number read from
/// JSON keeps its digits (<c>-1.10</c> gives <c>1.10</c>); <c>null</c> and the booleans cannot be negated.
/// </summary>
internal sealed class JqAbsBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "abs";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        return input switch
        {
            JqNumber number when number.Value < 0 || double.IsNaN(number.Value) => Negate(number),
            JqNull or JqBoolean => throw new JqError($"{JqValueDescription.Describe(input)} cannot be negated"),
            _ => input,
        };
    }

    private static JqNumber Negate(JqNumber number)
    {
        if (number.Literal is null)
        {
            return new JqNumber(-number.Value);
        }

        string negated = number.Literal[1..];
        _ = JqNumber.TryParseLiteral(Encoding.ASCII.GetBytes(negated), out JqNumber? literal);
        return literal!;
    }
}
