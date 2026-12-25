using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>
/// The filters that steer path mode as jq's bytecode does. <c>if</c> conditions and binding sources run in ordinary
/// mode; <c>and</c>/<c>or</c> run both sides in path mode, the right on the original input but after the left's path;
/// <c>//</c> keeps the paths of the left's truthy outputs; a <c>try</c> handler runs on the error at the path the
/// <c>try</c> began with; <c>reduce</c> gives its result at the path its initial value left, while <c>foreach</c> gives
/// each output at the path its update and extract left; destructuring follows the paths of the parts it takes.
/// </summary>
internal sealed partial class JqPathEvaluator
{
    private static JqValue Boolean(bool value) => value ? JqValue.True : JqValue.False;

    private JqGenerator<JqTrackedValue> EvaluateBinary(JqBinary node, JqTrackedValue input, JqScope scope) => node.Operator switch
    {
        JqBinaryOperator.And => EvaluateAndOr(node, input, scope, shortCircuitOn: false),
        JqBinaryOperator.Or => EvaluateAndOr(node, input, scope, shortCircuitOn: true),
        JqBinaryOperator.Alternative => EvaluateAlternative(node, input, scope),
        _ => Untracked(node, input, scope),
    };

    private JqFlatMap<JqTrackedValue, JqTrackedValue> EvaluateAndOr(JqBinary node, JqTrackedValue input, JqScope scope, bool shortCircuitOn)
    {
        return new JqFlatMap<JqTrackedValue, JqTrackedValue>(Generate(node.Left, input, scope), left => JqValueOrder.IsTruthy(left.Value) == shortCircuitOn
            ? new JqSingleOutput<JqTrackedValue>(left.WithValue(Boolean(shortCircuitOn)))
            : new JqMappedOutputs<JqTrackedValue, JqTrackedValue>(
                Generate(node.Right, left.WithValue(input.Value), scope),
                right => right.WithValue(Boolean(JqValueOrder.IsTruthy(right.Value)))));
    }

    private JqConcatenation<JqTrackedValue> EvaluateAlternative(JqBinary node, JqTrackedValue input, JqScope scope)
    {
        bool any = false;
        JqFlatMap<JqTrackedValue, JqTrackedValue> truthy = new(Generate(node.Left, input, scope), left =>
        {
            bool isTruthy = JqValueOrder.IsTruthy(left.Value);
            any |= isTruthy;
            return isTruthy ? new JqSingleOutput<JqTrackedValue>(left) : JqNoOutputs<JqTrackedValue>.Instance;
        });
        return new JqConcatenation<JqTrackedValue>(truthy, () => any ? JqNoOutputs<JqTrackedValue>.Instance : Generate(node.Right, input, scope));
    }

    private JqFlatMap<JqValue, JqTrackedValue> EvaluateIf(JqIf node, JqTrackedValue input, JqScope scope)
    {
        return new JqFlatMap<JqValue, JqTrackedValue>(interpreter.Generate(node.Condition, input.Value, scope), condition => JqValueOrder.IsTruthy(condition)
            ? Generate(node.Then, input, scope)
            : node.Else is null ? new JqSingleOutput<JqTrackedValue>(input) : Generate(node.Else, input, scope));
    }

    private JqCatchingGenerator<JqTrackedValue> EvaluateTry(JqTry node, JqTrackedValue input, JqScope scope)
    {
        return new JqCatchingGenerator<JqTrackedValue>(
            Generate(node.Body, input, scope),
            error => node.Handler is null ? JqNoOutputs<JqTrackedValue>.Instance : Generate(node.Handler, input.WithValue(error.Value), scope),
            catchesDownstream: false);
    }

    private JqBreakableGenerator<JqTrackedValue> EvaluateLabel(JqLabel node, JqTrackedValue input, JqScope scope)
    {
        JqValue token = interpreter.NewLabelToken();
        return new JqBreakableGenerator<JqTrackedValue>(Generate(node.Body, input, scope.WithLabel(node.Name, token)), token);
    }

    private JqFlatMap<JqValue, JqTrackedValue> EvaluateBind(JqBind node, JqTrackedValue input, JqScope scope)
    {
        return new JqFlatMap<JqValue, JqTrackedValue>(
            interpreter.Generate(node.Source, input.Value, scope),
            value => new JqFlatMap<JqTrackedBinding, JqTrackedValue>(
                JqPathPatterns.Bind(interpreter, node.Patterns, input.WithValue(value), scope),
                bound => Generate(node.Body, bound.Tracked.WithValue(input.Value), bound.Scope)));
    }

    private JqFlatMap<JqTrackedValue, JqTrackedBinding> BindEach(IReadOnlyList<JqPattern> patterns, JqNode source, JqTrackedValue input, JqScope scope)
    {
        return new JqFlatMap<JqTrackedValue, JqTrackedBinding>(Generate(source, input, scope), value => JqPathPatterns.Bind(interpreter, patterns, value, scope));
    }

    private JqFlatMap<JqTrackedValue, JqTrackedValue> EvaluateReduce(JqReduce node, JqTrackedValue input, JqScope scope)
    {
        return new JqFlatMap<JqTrackedValue, JqTrackedValue>(Generate(node.Initial, input, scope), initial => new JqMappedOutputs<JqValue, JqTrackedValue>(
            JqFolding.Fold(
                BindEach(node.Patterns, node.Source, initial.WithValue(input.Value), scope),
                initial.Value,
                (state, bound) => new JqMappedOutputs<JqTrackedValue, JqValue>(
                    Generate(node.Update, bound.Tracked.WithValue(state), bound.Scope),
                    updated => updated.Value)),
            initial.WithValue));
    }

    private JqFlatMap<JqTrackedValue, JqTrackedValue> EvaluateForeach(JqForeach node, JqTrackedValue input, JqScope scope)
    {
        return new JqFlatMap<JqTrackedValue, JqTrackedValue>(Generate(node.Initial, input, scope), initial => ForeachFrom(node, initial, input, scope));
    }

    // As in reduce, each update takes the state, leaving null until it gives an output.
    private JqFlatMap<JqTrackedBinding, JqTrackedValue> ForeachFrom(JqForeach node, JqTrackedValue initial, JqTrackedValue input, JqScope scope)
    {
        JqValue state = initial.Value;
        return new JqFlatMap<JqTrackedBinding, JqTrackedValue>(BindEach(node.Patterns, node.Source, initial.WithValue(input.Value), scope), bound =>
        {
            JqValue taken = state;
            state = JqValue.Null;
            return new JqFlatMap<JqTrackedValue, JqTrackedValue>(Generate(node.Update, bound.Tracked.WithValue(taken), bound.Scope), updated =>
            {
                state = updated.Value;
                return node.Extract is null ? new JqSingleOutput<JqTrackedValue>(updated) : Generate(node.Extract, updated, bound.Scope);
            });
        });
    }
}
