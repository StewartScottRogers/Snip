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
/// sources, value arguments, C builtins' arguments) run in the interpreter's ordinary mode. Like the interpreter,
/// each node makes a <see cref="JqGenerator{T}"/>, so recursion through pipes, commas, <c>if</c> and calls runs in
/// constant thread stack (ADR-0143).
/// </summary>
/// <param name="interpreter">The interpreter that runs everything that does not follow paths.</param>
internal sealed partial class JqPathEvaluator(JqInterpreter interpreter)
{
    private static readonly Dictionary<Type, Func<JqPathEvaluator, JqNode, JqTrackedValue, JqScope, JqGenerator<JqTrackedValue>>> Evaluators = new()
    {
        [typeof(JqIdentity)] = (_, _, input, _) => new JqSingleOutput<JqTrackedValue>(input),
        [typeof(JqRecurseAll)] = (_, _, input, _) => new JqEnumeratedOutputs<JqTrackedValue>(() => RecurseAll(input)),
        [typeof(JqIndex)] = (paths, node, input, scope) => paths.EvaluateIndex((JqIndex)node, input, scope),
        [typeof(JqSlice)] = (paths, node, input, scope) => paths.EvaluateSlice((JqSlice)node, input, scope),
        [typeof(JqIterate)] = (paths, node, input, scope) => new JqFlatMap<JqTrackedValue, JqTrackedValue>(paths.Generate(((JqIterate)node).Target, input, scope), target => new JqEnumeratedOutputs<JqTrackedValue>(() => Children(target, ((JqIterate)node).Optional))),
        [typeof(JqPipe)] = (paths, node, input, scope) => new JqFlatMap<JqTrackedValue, JqTrackedValue>(paths.Generate(((JqPipe)node).Left, input, scope), value => paths.Generate(((JqPipe)node).Right, value, scope)),
        [typeof(JqComma)] = (paths, node, input, scope) => new JqConcatenation<JqTrackedValue>(paths.Generate(((JqComma)node).Left, input, scope), () => paths.Generate(((JqComma)node).Right, input, scope)),
        [typeof(JqNegate)] = (paths, node, input, scope) => new JqMappedOutputs<JqTrackedValue, JqTrackedValue>(paths.Generate(((JqNegate)node).Operand, input, scope), value => value.WithValue(JqArithmetic.Negate(value.Value))),
        [typeof(JqBinary)] = (paths, node, input, scope) => paths.EvaluateBinary((JqBinary)node, input, scope),
        [typeof(JqArrayNode)] = (paths, node, input, scope) => new JqComputedOutput<JqTrackedValue>(() => input.WithValue(paths.Collect((JqArrayNode)node, input, scope))),
        [typeof(JqIf)] = (paths, node, input, scope) => paths.EvaluateIf((JqIf)node, input, scope),
        [typeof(JqTry)] = (paths, node, input, scope) => paths.EvaluateTry((JqTry)node, input, scope),
        [typeof(JqLabel)] = (paths, node, input, scope) => new JqDeferredGenerator<JqTrackedValue>(() => paths.EvaluateLabel((JqLabel)node, input, scope)),
        [typeof(JqBind)] = (paths, node, input, scope) => paths.EvaluateBind((JqBind)node, input, scope),
        [typeof(JqReduce)] = (paths, node, input, scope) => new JqEnumeratedOutputs<JqTrackedValue>(() => paths.EvaluateReduce((JqReduce)node, input, scope)),
        [typeof(JqForeach)] = (paths, node, input, scope) => new JqEnumeratedOutputs<JqTrackedValue>(() => paths.EvaluateForeach((JqForeach)node, input, scope)),
        [typeof(JqFunctionScope)] = (paths, node, input, scope) => paths.Generate(((JqFunctionScope)node).Body, input, JqInterpreter.Define(((JqFunctionScope)node).Definition, scope)),
        [typeof(JqCall)] = (paths, node, input, scope) => new JqDeferredGenerator<JqTrackedValue>(() => paths.EvaluateCall((JqCall)node, input, scope)),
        [typeof(JqAssignment)] = (paths, node, input, scope) => new JqEnumeratedOutputs<JqTrackedValue>(() => paths.EvaluateTrackedAssignment((JqAssignment)node, input, scope)),
    };

    /// <summary>
    /// Runs <c>path(f)</c>: the path of each output of f, raising <c>Invalid path expression with result X</c> for an
    /// output that is not the value at its path.
    /// </summary>
    public JqGenerator<JqValue> EvaluatePath(JqNode filter, JqValue input, JqScope scope)
    {
        return new JqMappedOutputs<JqTrackedValue, JqValue>(
            Generate(filter, JqTrackedValue.Root(input), scope),
            output => output.IsIntact ? output.PathValue : throw JqPathErrors.InvalidResult(output.Value));
    }

    /// <summary>Runs <c>getpath(p)</c> outside path mode: the value at each path p gives.</summary>
    public IEnumerable<JqValue> EvaluateGetPath(JqNode path, JqValue input, JqScope scope)
    {
        return interpreter.Evaluate(path, input, scope).Select(keys => JqPathEditing.GetPath(input, keys));
    }

    /// <summary>Runs a node in path mode on a tracked input.</summary>
    /// <returns>The node's outputs with their tracked paths, produced lazily.</returns>
    public IEnumerable<JqTrackedValue> Evaluate(JqNode node, JqTrackedValue input, JqScope scope) => JqDriver<JqTrackedValue>.Outputs(Generate(node, input, scope));

    /// <summary>Makes the path-mode generator of a node on a tracked input; nothing is evaluated until a driver runs it.</summary>
    public JqGenerator<JqTrackedValue> Generate(JqNode node, JqTrackedValue input, JqScope scope)
    {
        return Evaluators.TryGetValue(node.GetType(), out Func<JqPathEvaluator, JqNode, JqTrackedValue, JqScope, JqGenerator<JqTrackedValue>>? evaluator)
            ? evaluator(this, node, input, scope)
            : Untracked(node, input, scope);
    }

    // A filter that does not follow paths: its outputs at the input's path.
    private JqMappedOutputs<JqValue, JqTrackedValue> Untracked(JqNode node, JqTrackedValue input, JqScope scope)
    {
        return new JqMappedOutputs<JqValue, JqTrackedValue>(interpreter.Generate(node, input.Value, scope), input.WithValue);
    }

    private JqValue Collect(JqArrayNode node, JqTrackedValue input, JqScope scope)
    {
        IEnumerable<JqTrackedValue> elements = node.Content is null ? [] : Evaluate(node.Content, input, scope);
        return new Json.Values.JqArray(elements.Select(element => element.Value));
    }

    private JqGenerator<JqTrackedValue> EvaluateCall(JqCall call, JqTrackedValue input, JqScope scope)
    {
        if (scope.TryFindFunction(call.Name, call.Arguments.Count, out JqClosure? closure))
        {
            return new JqFlatMap<JqScope, JqTrackedValue>(
                interpreter.BindArguments(closure, call.Arguments, input.Value, scope),
                bound => Generate(closure.Body, input, bound));
        }

        return call is { Name: "getpath", Arguments.Count: 1 }
            ? new JqEnumeratedOutputs<JqTrackedValue>(() => TrackGetPath(call.Arguments[0], input, scope))
            : Untracked(call, input, scope);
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
