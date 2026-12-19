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
        JqBinaryOperator.And => new JqEnumeratedOutputs<JqTrackedValue>(() => EvaluateAndOr(node, input, scope, shortCircuitOn: false)),
        JqBinaryOperator.Or => new JqEnumeratedOutputs<JqTrackedValue>(() => EvaluateAndOr(node, input, scope, shortCircuitOn: true)),
        JqBinaryOperator.Alternative => new JqEnumeratedOutputs<JqTrackedValue>(() => EvaluateAlternative(node, input, scope)),
        _ => Untracked(node, input, scope),
    };

    private IEnumerable<JqTrackedValue> EvaluateAndOr(JqBinary node, JqTrackedValue input, JqScope scope, bool shortCircuitOn)
    {
        foreach (JqTrackedValue left in Evaluate(node.Left, input, scope))
        {
            if (JqValueOrder.IsTruthy(left.Value) == shortCircuitOn)
            {
                yield return left.WithValue(Boolean(shortCircuitOn));
                continue;
            }

            foreach (JqTrackedValue right in Evaluate(node.Right, left.WithValue(input.Value), scope))
            {
                yield return right.WithValue(Boolean(JqValueOrder.IsTruthy(right.Value)));
            }
        }
    }

    private IEnumerable<JqTrackedValue> EvaluateAlternative(JqBinary node, JqTrackedValue input, JqScope scope)
    {
        bool any = false;
        foreach (JqTrackedValue left in Evaluate(node.Left, input, scope))
        {
            if (JqValueOrder.IsTruthy(left.Value))
            {
                any = true;
                yield return left;
            }
        }

        if (!any)
        {
            foreach (JqTrackedValue right in Evaluate(node.Right, input, scope))
            {
                yield return right;
            }
        }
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
            error => node.Handler is null ? JqNoOutputs<JqTrackedValue>.Instance : Generate(node.Handler, input.WithValue(error.Value), scope));
    }

    private JqBreakableGenerator<JqTrackedValue> EvaluateLabel(JqLabel node, JqTrackedValue input, JqScope scope)
    {
        JqValue token = interpreter.NewLabelToken();
        return new JqBreakableGenerator<JqTrackedValue>(Generate(node.Body, input, scope.WithLabel(node.Name, token)), token);
    }

    private JqFlatMap<JqValue, JqTrackedValue> EvaluateBind(JqBind node, JqTrackedValue input, JqScope scope)
    {
        return new JqFlatMap<JqValue, JqTrackedValue>(interpreter.Generate(node.Source, input.Value, scope), value => node.Patterns.Count == 1
            ? BindBody(node, 0, input.WithValue(value), input.Value, scope)
            : BindAlternatives(node, 0, input.WithValue(value), input.Value, JqPatterns.WithNullVariables(node.Patterns, scope)));
    }

    private JqFlatMap<JqTrackedBinding, JqTrackedValue> BindBody(JqBind node, int index, JqTrackedValue value, JqValue input, JqScope scope)
    {
        return new JqFlatMap<JqTrackedBinding, JqTrackedValue>(
            new JqEnumeratedOutputs<JqTrackedBinding>(() => JqPathPatterns.Bind(interpreter, node.Patterns[index], value, scope)),
            bound => Generate(node.Body, bound.Tracked.WithValue(input), bound.Scope));
    }

    private JqGenerator<JqTrackedValue> BindAlternatives(JqBind node, int index, JqTrackedValue value, JqValue input, JqScope scope)
    {
        JqFlatMap<JqTrackedBinding, JqTrackedValue> outputs = BindBody(node, index, value, input, scope);
        return index == node.Patterns.Count - 1
            ? outputs
            : new JqCatchingGenerator<JqTrackedValue>(outputs, _ => BindAlternatives(node, index + 1, value, input, scope));
    }

    private IEnumerable<JqTrackedBinding> BindEach(IReadOnlyList<JqPattern> patterns, JqNode source, JqTrackedValue input, JqScope scope)
    {
        JqScope unbound = patterns.Count == 1 ? scope : JqPatterns.WithNullVariables(patterns, scope);
        return Evaluate(source, input, scope).SelectMany(value => JqPathPatterns.BindFirstMatching(interpreter, patterns, value, unbound));
    }

    private IEnumerable<JqTrackedValue> EvaluateReduce(JqReduce node, JqTrackedValue input, JqScope scope)
    {
        foreach (JqTrackedValue initial in Evaluate(node.Initial, input, scope))
        {
            JqValue state = initial.Value;
            foreach (JqTrackedBinding bound in BindEach(node.Patterns, node.Source, initial.WithValue(input.Value), scope))
            {
                state = Evaluate(node.Update, bound.Tracked.WithValue(state), bound.Scope).LastOrDefault()?.Value ?? JqValue.Null;
            }

            yield return initial.WithValue(state);
        }
    }

    private IEnumerable<JqTrackedValue> EvaluateForeach(JqForeach node, JqTrackedValue input, JqScope scope)
    {
        foreach (JqTrackedValue initial in Evaluate(node.Initial, input, scope))
        {
            JqValue state = initial.Value;
            foreach (JqTrackedBinding bound in BindEach(node.Patterns, node.Source, initial.WithValue(input.Value), scope))
            {
                foreach (JqTrackedValue updated in Evaluate(node.Update, bound.Tracked.WithValue(state), bound.Scope))
                {
                    state = updated.Value;
                    foreach (JqTrackedValue extracted in node.Extract is null ? [updated] : Evaluate(node.Extract, updated, bound.Scope))
                    {
                        yield return extracted;
                    }
                }
            }
        }
    }
}
