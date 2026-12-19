using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// The binary operators: <c>and</c> and <c>or</c>, which short-circuit, <c>//</c>, which yields the truthy outputs of its left side or else its right side (errors on the left propagate, as in jq-1.8.2), and the arithmetic and comparison
/// operators, which jq calls as C functions over every combination of their operands, the right varying slowest.
/// </summary>
internal sealed partial class JqInterpreter
{
    private static readonly Dictionary<JqBinaryOperator, Func<JqValue, JqValue, JqValue>> Operations = new()
    {
        [JqBinaryOperator.Add] = JqArithmetic.Add,
        [JqBinaryOperator.Subtract] = JqArithmetic.Subtract,
        [JqBinaryOperator.Multiply] = JqArithmetic.Multiply,
        [JqBinaryOperator.Divide] = JqArithmetic.Divide,
        [JqBinaryOperator.Modulo] = JqArithmetic.Modulo,
        [JqBinaryOperator.Equal] = (left, right) => Boolean(JqValueOrder.Compare(left, right) == 0),
        [JqBinaryOperator.NotEqual] = (left, right) => Boolean(JqValueOrder.Compare(left, right) != 0),
        [JqBinaryOperator.Less] = (left, right) => Boolean(JqValueOrder.Compare(left, right) < 0),
        [JqBinaryOperator.Greater] = (left, right) => Boolean(JqValueOrder.Compare(left, right) > 0),
        [JqBinaryOperator.LessOrEqual] = (left, right) => Boolean(JqValueOrder.Compare(left, right) <= 0),
        [JqBinaryOperator.GreaterOrEqual] = (left, right) => Boolean(JqValueOrder.Compare(left, right) >= 0),
    };

    private static JqValue Boolean(bool value) => value ? JqValue.True : JqValue.False;

    private JqGenerator<JqValue> EvaluateBinary(JqBinary node, JqValue input, JqScope scope) => node.Operator switch
    {
        JqBinaryOperator.And => new JqEnumeratedOutputs<JqValue>(() => EvaluateAndOr(node, input, scope, shortCircuitOn: false)),
        JqBinaryOperator.Or => new JqEnumeratedOutputs<JqValue>(() => EvaluateAndOr(node, input, scope, shortCircuitOn: true)),
        JqBinaryOperator.Alternative => new JqEnumeratedOutputs<JqValue>(() => EvaluateAlternative(node, input, scope)),
        _ => new JqMappedOutputs<JqValue[], JqValue>(
            new JqCombinationOutputs([Generator(node.Left, input, scope), Generator(node.Right, input, scope)]),
            operands => Operations[node.Operator](operands[0], operands[1])),
    };

    private IEnumerable<JqValue> EvaluateAndOr(JqBinary node, JqValue input, JqScope scope, bool shortCircuitOn)
    {
        foreach (JqValue left in Evaluate(node.Left, input, scope))
        {
            if (JqValueOrder.IsTruthy(left) == shortCircuitOn)
            {
                yield return Boolean(shortCircuitOn);
                continue;
            }

            foreach (JqValue right in Evaluate(node.Right, input, scope))
            {
                yield return Boolean(JqValueOrder.IsTruthy(right));
            }
        }
    }

    private IEnumerable<JqValue> EvaluateAlternative(JqBinary node, JqValue input, JqScope scope)
    {
        bool any = false;
        foreach (JqValue left in Evaluate(node.Left, input, scope))
        {
            if (JqValueOrder.IsTruthy(left))
            {
                any = true;
                yield return left;
            }
        }

        if (!any)
        {
            foreach (JqValue right in Evaluate(node.Right, input, scope))
            {
                yield return right;
            }
        }
    }
}
