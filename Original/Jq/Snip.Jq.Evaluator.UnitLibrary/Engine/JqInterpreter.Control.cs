using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// The nodes that steer evaluation: <c>if</c>, <c>try</c>, <c>label</c> (whose <c>break</c> raises the error <c>{"__jq": n}</c> for the label's run-time number n, as jq does, so <c>try</c> catches it), <c>as</c> bindings with <c>?//</c>,
/// <c>reduce</c> and <c>foreach</c>.
/// </summary>
internal sealed partial class JqInterpreter
{
    private IEnumerable<JqValue> EvaluateIf(JqIf node, JqValue input, JqScope scope)
    {
        return Evaluate(node.Condition, input, scope).SelectMany(condition => JqValueOrder.IsTruthy(condition)
            ? Evaluate(node.Then, input, scope)
            : node.Else is null ? [input] : Evaluate(node.Else, input, scope));
    }

    private IEnumerable<JqValue> EvaluateTry(JqTry node, JqValue input, JqScope scope)
    {
        return JqGenerators.Catching(
            Evaluate(node.Body, input, scope),
            error => node.Handler is null ? [] : Evaluate(node.Handler, error.Value, scope));
    }

    private IEnumerable<JqValue> EvaluateLabel(JqLabel node, JqValue input, JqScope scope)
    {
        JqValue token = NewLabelToken();
        return JqGenerators.UntilBreak(Evaluate(node.Body, input, scope.WithLabel(node.Name, token)), token);
    }

    /// <summary>
    /// Gets the error value the <c>break</c> of a newly entered <c>label</c> raises, <c>{"__jq": n}</c> for the next
    /// run-time number n, shared with path tracking so no two labels' tokens are equal.
    /// </summary>
    public JqValue NewLabelToken() => new Json.Values.JqObject([new("__jq", new JqNumber(nextLabel++))]);

    private IEnumerable<JqValue> EvaluateBind(JqBind node, JqValue input, JqScope scope)
    {
        return Evaluate(node.Source, input, scope).SelectMany(value => node.Patterns.Count == 1
            ? JqPatterns.Bind(this, node.Patterns[0], value, scope).SelectMany(bound => Evaluate(node.Body, input, bound))
            : BindAlternatives(node, 0, value, input, JqPatterns.WithNullVariables(node.Patterns, scope)));
    }

    private IEnumerable<JqValue> BindAlternatives(JqBind node, int index, JqValue value, JqValue input, JqScope scope)
    {
        IEnumerable<JqValue> outputs = JqPatterns.Bind(this, node.Patterns[index], value, scope)
            .SelectMany(bound => Evaluate(node.Body, input, bound));
        return index == node.Patterns.Count - 1
            ? outputs
            : JqGenerators.Catching(outputs, _ => BindAlternatives(node, index + 1, value, input, scope));
    }

    private IEnumerable<JqScope> BindEach(IReadOnlyList<JqPattern> patterns, JqNode source, JqValue input, JqScope scope)
    {
        JqScope unbound = patterns.Count == 1 ? scope : JqPatterns.WithNullVariables(patterns, scope);
        return Evaluate(source, input, scope).SelectMany(value => JqPatterns.BindFirstMatching(this, patterns, value, unbound));
    }

    private IEnumerable<JqValue> EvaluateReduce(JqReduce node, JqValue input, JqScope scope)
    {
        foreach (JqValue initial in Evaluate(node.Initial, input, scope))
        {
            JqValue state = initial;
            foreach (JqScope bound in BindEach(node.Patterns, node.Source, input, scope))
            {
                state = Evaluate(node.Update, state, bound).LastOrDefault() ?? JqValue.Null;
            }

            yield return state;
        }
    }

    private IEnumerable<JqValue> EvaluateForeach(JqForeach node, JqValue input, JqScope scope)
    {
        foreach (JqValue initial in Evaluate(node.Initial, input, scope))
        {
            JqValue state = initial;
            foreach (JqScope bound in BindEach(node.Patterns, node.Source, input, scope))
            {
                foreach (JqValue updated in Evaluate(node.Update, state, bound))
                {
                    state = updated;
                    foreach (JqValue extracted in node.Extract is null ? [updated] : Evaluate(node.Extract, updated, bound))
                    {
                        yield return extracted;
                    }
                }
            }
        }
    }
}
