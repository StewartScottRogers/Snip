using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;
using JqArrayNode = Snip.Jq.Parser.Syntax.JqArray;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>
/// jq's path mode, as <c>path(f)</c> runs f: each output carries the path tracked to it. Indexing, iteration,
/// <c>..</c>, <c>getpath</c>, pipes, <c>if</c>, <c>//</c>, <c>try</c>, <c>label</c>, bindings, <c>reduce</c>,
/// <c>foreach</c> and jq-defined functions follow paths; any other filter gives a value with the path unchanged,
/// which is an invalid path unless it is the very value found there. Sub-expressions (keys, conditions, binding
/// sources, value arguments, C builtins' arguments) run in the interpreter's ordinary mode.
/// </summary>
/// <param name="interpreter">The interpreter that runs everything that does not follow paths.</param>
internal sealed partial class JqPathEvaluator(JqInterpreter interpreter)
{
    private static readonly Dictionary<Type, Func<JqPathEvaluator, JqNode, JqTrackedValue, JqScope, IEnumerable<JqTrackedValue>>> Evaluators = new()
    {
        [typeof(JqIdentity)] = (_, _, input, _) => [input],
        [typeof(JqRecurseAll)] = (_, _, input, _) => RecurseAll(input),
        [typeof(JqIndex)] = (paths, node, input, scope) => paths.EvaluateIndex((JqIndex)node, input, scope),
        [typeof(JqSlice)] = (paths, node, input, scope) => paths.EvaluateSlice((JqSlice)node, input, scope),
        [typeof(JqIterate)] = (paths, node, input, scope) => paths.Evaluate(((JqIterate)node).Target, input, scope).SelectMany(target => Children(target, ((JqIterate)node).Optional)),
        [typeof(JqPipe)] = (paths, node, input, scope) => paths.Evaluate(((JqPipe)node).Left, input, scope).SelectMany(value => paths.Evaluate(((JqPipe)node).Right, value, scope)),
        [typeof(JqComma)] = (paths, node, input, scope) => paths.Evaluate(((JqComma)node).Left, input, scope).Concat(paths.Evaluate(((JqComma)node).Right, input, scope)),
        [typeof(JqNegate)] = (paths, node, input, scope) => paths.Evaluate(((JqNegate)node).Operand, input, scope).Select(value => value.WithValue(JqArithmetic.Negate(value.Value))),
        [typeof(JqBinary)] = (paths, node, input, scope) => paths.EvaluateBinary((JqBinary)node, input, scope),
        [typeof(JqArrayNode)] = (paths, node, input, scope) => [input.WithValue(paths.Collect((JqArrayNode)node, input, scope))],
        [typeof(JqIf)] = (paths, node, input, scope) => paths.EvaluateIf((JqIf)node, input, scope),
        [typeof(JqTry)] = (paths, node, input, scope) => paths.EvaluateTry((JqTry)node, input, scope),
        [typeof(JqLabel)] = (paths, node, input, scope) => paths.EvaluateLabel((JqLabel)node, input, scope),
        [typeof(JqBind)] = (paths, node, input, scope) => paths.EvaluateBind((JqBind)node, input, scope),
        [typeof(JqReduce)] = (paths, node, input, scope) => paths.EvaluateReduce((JqReduce)node, input, scope),
        [typeof(JqForeach)] = (paths, node, input, scope) => paths.EvaluateForeach((JqForeach)node, input, scope),
        [typeof(JqFunctionScope)] = (paths, node, input, scope) => paths.Evaluate(((JqFunctionScope)node).Body, input, JqInterpreter.Define(((JqFunctionScope)node).Definition, scope)),
        [typeof(JqCall)] = (paths, node, input, scope) => paths.EvaluateCall((JqCall)node, input, scope),
        [typeof(JqAssignment)] = (paths, node, input, scope) => paths.EvaluateTrackedAssignment((JqAssignment)node, input, scope),
    };

    /// <summary>
    /// Runs <c>path(f)</c>: the path of each output of f, raising <c>Invalid path expression with result X</c> for an
    /// output that is not the value at its path.
    /// </summary>
    public IEnumerable<JqValue> EvaluatePath(JqNode filter, JqValue input, JqScope scope)
    {
        return Evaluate(filter, JqTrackedValue.Root(input), scope)
            .Select(output => output.IsIntact ? output.PathValue : throw JqPathErrors.InvalidResult(output.Value));
    }

    /// <summary>Runs <c>getpath(p)</c> outside path mode: the value at each path p gives.</summary>
    public IEnumerable<JqValue> EvaluateGetPath(JqNode path, JqValue input, JqScope scope)
    {
        return interpreter.Evaluate(path, input, scope).Select(keys => JqPathEditing.GetPath(input, keys));
    }

    /// <summary>Runs a node in path mode on a tracked input.</summary>
    /// <returns>The node's outputs with their tracked paths, produced lazily.</returns>
    public IEnumerable<JqTrackedValue> Evaluate(JqNode node, JqTrackedValue input, JqScope scope)
    {
        IEnumerable<JqTrackedValue> outputs = Evaluators.TryGetValue(node.GetType(), out Func<JqPathEvaluator, JqNode, JqTrackedValue, JqScope, IEnumerable<JqTrackedValue>>? evaluator)
            ? evaluator(this, node, input, scope)
            : interpreter.Evaluate(node, input.Value, scope).Select(input.WithValue);
        foreach (JqTrackedValue output in outputs)
        {
            yield return output;
        }
    }

    private JqValue Collect(JqArrayNode node, JqTrackedValue input, JqScope scope)
    {
        IEnumerable<JqTrackedValue> elements = node.Content is null ? [] : Evaluate(node.Content, input, scope);
        return new Json.Values.JqArray(elements.Select(element => element.Value));
    }

    private IEnumerable<JqTrackedValue> EvaluateCall(JqCall call, JqTrackedValue input, JqScope scope)
    {
        if (scope.TryFindFunction(call.Name, call.Arguments.Count, out JqClosure? closure))
        {
            return interpreter.BindArguments(closure, call.Arguments, input.Value, scope)
                .SelectMany(bound => Evaluate(closure.Body, input, bound));
        }

        return call is { Name: "getpath", Arguments.Count: 1 }
            ? TrackGetPath(call.Arguments[0], input, scope)
            : interpreter.Evaluate(call, input.Value, scope).Select(input.WithValue);
    }

    private IEnumerable<JqTrackedValue> TrackGetPath(JqNode path, JqTrackedValue input, JqScope scope)
    {
        return interpreter.Evaluate(path, input.Value, scope).Select(keys =>
        {
            JqValue found = JqPathEditing.GetPath(input.Value, keys);
            return input.IsIntact ? input.StepAll(((Json.Values.JqArray)keys).Elements, found) : input.WithValue(found);
        });
    }
}
