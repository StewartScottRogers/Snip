using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// The nodes that steer evaluation: <c>if</c>, <c>try</c>, <c>label</c> (whose <c>break</c> raises the error <c>{"__jq": n}</c> for the label's run-time number n, as jq does, so <c>try</c> catches it), <c>as</c> bindings with <c>?//</c>,
/// <c>reduce</c> and <c>foreach</c>.
/// </summary>
internal sealed partial class JqInterpreter
{
    private JqGenerator<JqValue> EvaluateIf(JqIf node, JqValue input, JqScope scope)
    {
        return new JqFlatMap<JqValue, JqValue>(Generate(node.Condition, input, scope), condition => JqValueOrder.IsTruthy(condition)
            ? Generate(node.Then, input, scope)
            : node.Else is null ? new JqSingleOutput<JqValue>(input) : Generate(node.Else, input, scope));
    }

    private JqCatchingGenerator<JqValue> EvaluateTry(JqTry node, JqValue input, JqScope scope)
    {
        return new JqCatchingGenerator<JqValue>(
            Generate(node.Body, input, scope),
            error => node.Handler is null ? JqNoOutputs<JqValue>.Instance : Generate(node.Handler, error.Value, scope),
            catchesDownstream: false);
    }

    private JqBreakableGenerator<JqValue> EvaluateLabel(JqLabel node, JqValue input, JqScope scope)
    {
        JqValue token = NewLabelToken();
        return new JqBreakableGenerator<JqValue>(Generate(node.Body, input, scope.WithLabel(node.Name, token)), token);
    }

    /// <summary>
    /// Gets the error value the <c>break</c> of a newly entered <c>label</c> raises, <c>{"__jq": n}</c> for the next
    /// run-time number n, shared with path tracking so no two labels' tokens are equal.
    /// </summary>
    public JqValue NewLabelToken() => new Json.Values.JqObject([new("__jq", new JqNumber(nextLabel++))]);

    private JqFlatMap<JqValue, JqValue> EvaluateBind(JqBind node, JqValue input, JqScope scope)
    {
        return new JqFlatMap<JqValue, JqValue>(
            Generate(node.Source, input, scope),
            value => new JqFlatMap<JqScope, JqValue>(JqPatterns.Bind(this, node.Patterns, value, scope), bound => Generate(node.Body, input, bound)));
    }

    private JqFlatMap<JqValue, JqScope> BindEach(IReadOnlyList<JqPattern> patterns, JqNode source, JqValue input, JqScope scope)
    {
        return new JqFlatMap<JqValue, JqScope>(Generate(source, input, scope), value => JqPatterns.Bind(this, patterns, value, scope));
    }

    private JqMappedOutputs<JqValue, JqValue> EvaluateReduce(JqReduce node, JqValue input, JqScope scope)
    {
        return new JqMappedOutputs<JqValue, JqValue>(
            Generate(node.Initial, input, scope),
            initial => JqFolding.Fold(BindEach(node.Patterns, node.Source, input, scope), initial, (state, bound) => Generate(node.Update, state, bound)));
    }

    private JqFlatMap<JqValue, JqValue> EvaluateForeach(JqForeach node, JqValue input, JqScope scope)
    {
        return new JqFlatMap<JqValue, JqValue>(Generate(node.Initial, input, scope), initial => ForeachFrom(node, initial, input, scope));
    }

    // As in reduce, each update takes the state, leaving null until it gives an output.
    private JqFlatMap<JqScope, JqValue> ForeachFrom(JqForeach node, JqValue initial, JqValue input, JqScope scope)
    {
        JqValue state = initial;
        return new JqFlatMap<JqScope, JqValue>(BindEach(node.Patterns, node.Source, input, scope), bound =>
        {
            JqValue taken = state;
            state = JqValue.Null;
            return new JqFlatMap<JqValue, JqValue>(Generate(node.Update, taken, bound), updated =>
            {
                state = updated;
                return node.Extract is null ? new JqSingleOutput<JqValue>(updated) : Generate(node.Extract, updated, bound);
            });
        });
    }
}
