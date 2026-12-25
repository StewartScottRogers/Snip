using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// The binary operators: <c>and</c> and <c>or</c>, which short-circuit, <c>//</c>, which yields the truthy outputs of its left side or else its right side (errors on the left propagate, as in jq-1.8.2), and the arithmetic and comparison
/// operators, which jq calls as C functions over every combination of their operands, the right varying slowest.
/// </summary>
internal sealed partial class JqInterpreter
{
    private static readonly Dictionary<JqBinaryOperator, Func<JqValue, JqValue, CancellationToken, JqValue>> Operations = new()
    {
        [JqBinaryOperator.Add] = JqArithmetic.Add,
        [JqBinaryOperator.Subtract] = JqArithmetic.Subtract,
        [JqBinaryOperator.Multiply] = JqArithmetic.Multiply,
        [JqBinaryOperator.Divide] = JqArithmetic.Divide,
        [JqBinaryOperator.Modulo] = JqArithmetic.Modulo,
        [JqBinaryOperator.Equal] = (left, right, cancellation) => Boolean(JqValueOrder.Compare(left, right, cancellation) == 0),
        [JqBinaryOperator.NotEqual] = (left, right, cancellation) => Boolean(JqValueOrder.Compare(left, right, cancellation) != 0),
        [JqBinaryOperator.Less] = (left, right, cancellation) => Boolean(JqValueOrder.Compare(left, right, cancellation) < 0),
        [JqBinaryOperator.Greater] = (left, right, cancellation) => Boolean(JqValueOrder.Compare(left, right, cancellation) > 0),
        [JqBinaryOperator.LessOrEqual] = (left, right, cancellation) => Boolean(JqValueOrder.Compare(left, right, cancellation) <= 0),
        [JqBinaryOperator.GreaterOrEqual] = (left, right, cancellation) => Boolean(JqValueOrder.Compare(left, right, cancellation) >= 0),
    };

    private static JqValue Boolean(bool value) => value ? JqValue.True : JqValue.False;

    private JqGenerator<JqValue> EvaluateBinary(JqBinary node, JqValue input, JqScope scope) => node.Operator switch
    {
        JqBinaryOperator.And => EvaluateAndOr(node, input, scope, shortCircuitOn: false),
        JqBinaryOperator.Or => EvaluateAndOr(node, input, scope, shortCircuitOn: true),
        JqBinaryOperator.Alternative => EvaluateAlternative(node, input, scope),
        _ => new JqMappedOutputs<JqValue[], JqValue>(
            new JqCombinationOutputs([Generator(node.Left, input, scope), Generator(node.Right, input, scope)]),
            operands => Operations[node.Operator](operands[0], operands[1], Cancellation)),
    };

    private JqFlatMap<JqValue, JqValue> EvaluateAndOr(JqBinary node, JqValue input, JqScope scope, bool shortCircuitOn)
    {
        return new JqFlatMap<JqValue, JqValue>(Generate(node.Left, input, scope), left => JqValueOrder.IsTruthy(left) == shortCircuitOn
            ? new JqSingleOutput<JqValue>(Boolean(shortCircuitOn))
            : new JqMappedOutputs<JqValue, JqValue>(Generate(node.Right, input, scope), right => Boolean(JqValueOrder.IsTruthy(right))));
    }

    private JqConcatenation<JqValue> EvaluateAlternative(JqBinary node, JqValue input, JqScope scope)
    {
        bool any = false;
        JqFlatMap<JqValue, JqValue> truthy = new(Generate(node.Left, input, scope), left =>
        {
            bool isTruthy = JqValueOrder.IsTruthy(left);
            any |= isTruthy;
            return isTruthy ? new JqSingleOutput<JqValue>(left) : JqNoOutputs<JqValue>.Instance;
        });
        return new JqConcatenation<JqValue>(truthy, () => any ? JqNoOutputs<JqValue>.Instance : Generate(node.Right, input, scope));
    }
}
