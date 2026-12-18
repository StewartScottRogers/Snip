using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Paths;
using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Runs a jq syntax tree as a generator: each node, given an input value and a scope, yields its outputs lazily and
/// raises <see cref="JqError"/> for a jq error. One method per kind of node, found through a table by node type.
/// </summary>
internal sealed partial class JqInterpreter
{
    private static readonly Dictionary<Type, Func<JqInterpreter, JqNode, JqValue, JqScope, IEnumerable<JqValue>>> Evaluators = new()
    {
        [typeof(JqIdentity)] = (_, _, input, _) => [input],
        [typeof(JqRecurseAll)] = (_, _, input, _) => JqIndexing.RecurseAll(input),
        [typeof(JqConstant)] = (_, node, _, _) => [ConstantValue((JqConstant)node)],
        [typeof(Parser.Syntax.JqString)] = (interpreter, node, input, scope) => interpreter.EvaluateString((Parser.Syntax.JqString)node, input, scope),
        [typeof(JqFormat)] = (interpreter, node, input, _) => [interpreter.Format(((JqFormat)node).Name, input)],
        [typeof(Parser.Syntax.JqArray)] = (interpreter, node, input, scope) => interpreter.EvaluateArray((Parser.Syntax.JqArray)node, input, scope),
        [typeof(Parser.Syntax.JqObject)] = (interpreter, node, input, scope) => interpreter.EvaluateObject((Parser.Syntax.JqObject)node, input, scope),
        [typeof(JqLocation)] = (_, node, _, _) => [LocationValue((JqLocation)node)],
        [typeof(JqVariable)] = (interpreter, node, _, scope) => [interpreter.VariableValue((JqVariable)node, scope)],
        [typeof(JqIndex)] = (interpreter, node, input, scope) => interpreter.EvaluateIndex((JqIndex)node, input, scope),
        [typeof(JqSlice)] = (interpreter, node, input, scope) => interpreter.EvaluateSlice((JqSlice)node, input, scope),
        [typeof(JqIterate)] = (interpreter, node, input, scope) => interpreter.EvaluateIterate((JqIterate)node, input, scope),
        [typeof(JqPipe)] = (interpreter, node, input, scope) => interpreter.EvaluatePipe((JqPipe)node, input, scope),
        [typeof(JqComma)] = (interpreter, node, input, scope) => interpreter.EvaluateComma((JqComma)node, input, scope),
        [typeof(JqNegate)] = (interpreter, node, input, scope) => interpreter.Evaluate(((JqNegate)node).Operand, input, scope).Select(JqArithmetic.Negate),
        [typeof(JqBinary)] = (interpreter, node, input, scope) => interpreter.EvaluateBinary((JqBinary)node, input, scope),
        [typeof(JqIf)] = (interpreter, node, input, scope) => interpreter.EvaluateIf((JqIf)node, input, scope),
        [typeof(JqTry)] = (interpreter, node, input, scope) => interpreter.EvaluateTry((JqTry)node, input, scope),
        [typeof(JqLabel)] = (interpreter, node, input, scope) => interpreter.EvaluateLabel((JqLabel)node, input, scope),
        [typeof(JqBreak)] = (_, node, _, scope) => throw new JqError(scope.FindLabel(((JqBreak)node).Label)),
        [typeof(JqBind)] = (interpreter, node, input, scope) => interpreter.EvaluateBind((JqBind)node, input, scope),
        [typeof(JqReduce)] = (interpreter, node, input, scope) => interpreter.EvaluateReduce((JqReduce)node, input, scope),
        [typeof(JqForeach)] = (interpreter, node, input, scope) => interpreter.EvaluateForeach((JqForeach)node, input, scope),
        [typeof(JqFunctionScope)] = (interpreter, node, input, scope) => interpreter.EvaluateFunctionScope((JqFunctionScope)node, input, scope),
        [typeof(JqCall)] = (interpreter, node, input, scope) => interpreter.EvaluateCall((JqCall)node, input, scope),
        [typeof(JqAssignment)] = (interpreter, node, input, scope) => interpreter.paths.EvaluateAssignment((JqAssignment)node, input, scope),
    };

    private readonly JqBuiltinCatalogue catalogue;
    private readonly JqRunContext context;
    private readonly JqPathEvaluator paths;
    private int nextLabel;

    /// <summary>
    /// Initializes a new instance of the <see cref="JqInterpreter"/> class.
    /// </summary>
    /// <param name="catalogue">The builtins calls may reach.</param>
    /// <param name="context">The host's inputs, environment and global variables.</param>
    public JqInterpreter(JqBuiltinCatalogue catalogue, JqRunContext context)
    {
        this.catalogue = catalogue;
        this.context = context;
        paths = new JqPathEvaluator(this);
    }

    /// <summary>
    /// Evaluates a node against an input in a scope.
    /// </summary>
    /// <returns>The node's outputs, produced lazily.</returns>
    public IEnumerable<JqValue> Evaluate(JqNode node, JqValue input, JqScope scope)
    {
        foreach (JqValue value in Dispatch(node, input, scope))
        {
            yield return value;
        }
    }

    private IEnumerable<JqValue> Dispatch(JqNode node, JqValue input, JqScope scope)
    {
        return Evaluators.TryGetValue(node.GetType(), out Func<JqInterpreter, JqNode, JqValue, JqScope, IEnumerable<JqValue>>? evaluator)
            ? evaluator(this, node, input, scope)
            : throw new JqError($"{node} is not yet ported to snip json");
    }

    private IEnumerable<JqValue> EvaluatePipe(JqPipe node, JqValue input, JqScope scope)
    {
        return Evaluate(node.Left, input, scope).SelectMany(value => Evaluate(node.Right, value, scope));
    }

    private IEnumerable<JqValue> EvaluateComma(JqComma node, JqValue input, JqScope scope)
    {
        return Evaluate(node.Left, input, scope).Concat(Evaluate(node.Right, input, scope));
    }

    private Func<IEnumerable<JqValue>> Generator(JqNode node, JqValue input, JqScope scope)
    {
        return () => Evaluate(node, input, scope);
    }
}
