using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>
/// The assignment operators, as jq-1.8.2's builtin.jq and parser define them. <c>a = b</c> is
/// <c>_assign(a; b)</c>: for each output $v of b, every path of a set to $v. <c>a |= f</c> is <c>_modify(a; f)</c>:
/// each path of a, taken from the input, set to the first output of f on the value there, or deleted when f has none,
/// the deletions made together at the end. <c>a op= b</c> is, for each output $v of b, <c>_modify(a; . op $v)</c>, and
/// <c>a //= b</c> is <c>_modify(a; . // $v)</c>.
/// </summary>
internal sealed partial class JqPathEvaluator
{
    private static readonly Dictionary<JqAssignmentOperator, Func<JqValue, JqValue, JqValue>> Operations = new()
    {
        [JqAssignmentOperator.Add] = JqArithmetic.Add,
        [JqAssignmentOperator.Subtract] = JqArithmetic.Subtract,
        [JqAssignmentOperator.Multiply] = JqArithmetic.Multiply,
        [JqAssignmentOperator.Divide] = JqArithmetic.Divide,
        [JqAssignmentOperator.Modulo] = JqArithmetic.Modulo,
        [JqAssignmentOperator.Alternative] = (current, operand) => JqValueOrder.IsTruthy(current) ? current : operand,
    };

    /// <summary>Runs an assignment: its outputs, each the input changed.</summary>
    public IEnumerable<JqValue> EvaluateAssignment(JqAssignment node, JqValue input, JqScope scope)
    {
        return node.Operator == JqAssignmentOperator.Assign
            ? interpreter.Evaluate(node.Value, input, scope).Select(value => AssignAll(node.Target, input, scope, value))
            : Modifications(node, input, scope).Select(modified => JqPathEditing.DeletePaths(modified.Result, modified.Deletions));
    }

    private static Json.Values.JqArray PairOf((JqValue Result, Json.Values.JqArray Deletions) modified) => new([modified.Result, modified.Deletions]);

    /// <summary>
    /// Runs an assignment in path mode. <c>=</c> gives its result at the input's path, a path only when nothing was
    /// assigned; an update raises the invalid path error jq's <c>_modify</c> raises when it takes element 0 of its
    /// <c>[result, deletions]</c> pair.
    /// </summary>
    private IEnumerable<JqTrackedValue> EvaluateTrackedAssignment(JqAssignment node, JqTrackedValue input, JqScope scope)
    {
        return node.Operator == JqAssignmentOperator.Assign
            ? EvaluateAssignment(node, input.Value, scope).Select(input.WithValue)
            : Modifications(node, input.Value, scope).Select<(JqValue, Json.Values.JqArray), JqTrackedValue>(
                modified => throw JqPathErrors.InvalidAccess(new JqNumber(0), PairOf(modified)));
    }

    private JqValue AssignAll(JqNode target, JqValue input, JqScope scope, JqValue value)
    {
        return JqDriver<JqValue>.Outputs(EvaluatePath(target, input, scope)).Aggregate(input, (result, path) => JqPathEditing.SetPath(result, path, value));
    }

    private IEnumerable<(JqValue Result, Json.Values.JqArray Deletions)> Modifications(JqAssignment node, JqValue input, JqScope scope)
    {
        if (node.Operator == JqAssignmentOperator.Update)
        {
            return [Modify(node.Target, input, scope, current => interpreter.Evaluate(node.Value, current, scope))];
        }

        Func<JqValue, JqValue, JqValue> operation = Operations[node.Operator];
        return interpreter.Evaluate(node.Value, input, scope)
            .Select(operand => Modify(node.Target, input, scope, current => [operation(current, operand)]));
    }

    private (JqValue Result, Json.Values.JqArray Deletions) Modify(JqNode target, JqValue input, JqScope scope, Func<JqValue, IEnumerable<JqValue>> update)
    {
        JqValue result = input;
        List<JqValue> deletions = [];
        foreach (JqValue path in JqDriver<JqValue>.Outputs(EvaluatePath(target, input, scope)))
        {
            JqValue? updated = update(JqPathEditing.GetPath(result, path)).FirstOrDefault();
            if (updated is null)
            {
                deletions.Add(path);
            }
            else
            {
                result = JqPathEditing.SetPath(result, path, updated);
            }
        }

        return (result, new Json.Values.JqArray(deletions));
    }
}
