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
    private static readonly Dictionary<JqAssignmentOperator, Func<JqValue, JqValue, CancellationToken, JqValue>> Operations = new()
    {
        [JqAssignmentOperator.Add] = JqArithmetic.Add,
        [JqAssignmentOperator.Subtract] = JqArithmetic.Subtract,
        [JqAssignmentOperator.Multiply] = JqArithmetic.Multiply,
        [JqAssignmentOperator.Divide] = JqArithmetic.Divide,
        [JqAssignmentOperator.Modulo] = JqArithmetic.Modulo,
        [JqAssignmentOperator.Alternative] = (current, operand, _) => JqValueOrder.IsTruthy(current) ? current : operand,
    };

    /// <summary>Runs an assignment: its outputs, each the input changed.</summary>
    public JqGenerator<JqValue> EvaluateAssignment(JqAssignment node, JqValue input, JqScope scope)
    {
        return node.Operator == JqAssignmentOperator.Assign
            ? new JqFlatMap<JqValue, JqValue>(interpreter.Generate(node.Value, input, scope), value => AssignAll(node.Target, input, scope, value))
            : new JqMappedOutputs<JqPathModification, JqValue>(Modifications(node, input, scope), modification => modification.Finish());
    }

    /// <summary>
    /// Runs an assignment in path mode. <c>=</c> gives its result at the input's path, a path only when nothing was
    /// assigned; an update raises the invalid path error jq's <c>_modify</c> raises when it takes element 0 of its
    /// <c>[result, deletions]</c> pair.
    /// </summary>
    private JqGenerator<JqTrackedValue> EvaluateTrackedAssignment(JqAssignment node, JqTrackedValue input, JqScope scope)
    {
        return node.Operator == JqAssignmentOperator.Assign
            ? new JqMappedOutputs<JqValue, JqTrackedValue>(EvaluateAssignment(node, input.Value, scope), input.WithValue)
            : new JqMappedOutputs<JqPathModification, JqTrackedValue>(
                Modifications(node, input.Value, scope),
                modification => throw JqPathErrors.InvalidAccess(new JqNumber(0), modification.State));
    }

    private JqGenerator<JqValue> AssignAll(JqNode target, JqValue input, JqScope scope, JqValue value)
    {
        return JqFolding.Fold(
            EvaluatePath(target, input, scope),
            input,
            (state, path) => new JqComputedOutput<JqValue>(() => JqPathEditing.SetPath(state, path, value, interpreter.Cancellation)));
    }

    private JqGenerator<JqPathModification> Modifications(JqAssignment node, JqValue input, JqScope scope)
    {
        if (node.Operator == JqAssignmentOperator.Update)
        {
            return Modify(node.Target, input, scope, current => interpreter.Generate(node.Value, current, scope));
        }

        Func<JqValue, JqValue, CancellationToken, JqValue> operation = Operations[node.Operator];
        return new JqFlatMap<JqValue, JqPathModification>(
            interpreter.Generate(node.Value, input, scope),
            operand => Modify(node.Target, input, scope, current => new JqComputedOutput<JqValue>(() => operation(current, operand, interpreter.Cancellation))));
    }

    // Runs the update of one path after another; the updates themselves have no outputs.
    private JqConcatenation<JqPathModification> Modify(JqNode target, JqValue input, JqScope scope, Func<JqValue, JqGenerator<JqValue>> update)
    {
        JqPathModification modification = new(input, interpreter.Cancellation);
        return new JqConcatenation<JqPathModification>(
            new JqFlatMap<JqValue, JqPathModification>(EvaluatePath(target, input, scope), path => modification.UpdatePath(path, update, interpreter.NewLabelToken())),
            () => new JqSingleOutput<JqPathModification>(modification));
    }
}
