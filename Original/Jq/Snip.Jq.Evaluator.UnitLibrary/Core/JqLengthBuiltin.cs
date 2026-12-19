using System.Text;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>length</c>: an array's elements, an object's keys, a string's code points, a number's absolute value (a
/// literal keeps its digits: <c>-1.000</c> gives <c>1.000</c>), 0 for <c>null</c>; a boolean has no length.
/// </summary>
internal sealed class JqLengthBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "length";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => input switch
    {
        JqArray array => new JqNumber(array.Elements.Count),
        JqObject value => new JqNumber(value.Count),
        JqString text => new JqNumber(text.Value.EnumerateRunes().Count()),
        JqNumber number => AbsoluteValue(number),
        JqBoolean => throw JqTypeErrors.For(input, "has no length"),
        _ => new JqNumber(0),
    };

    private static JqNumber AbsoluteValue(JqNumber number)
    {
        if (number.Literal is not null)
        {
            JqNumber.TryParseLiteral(Encoding.ASCII.GetBytes(number.Literal.TrimStart('-')), out JqNumber? literal);
            return literal!;
        }

        return new JqNumber(Math.Abs(number.Value));
    }
}
