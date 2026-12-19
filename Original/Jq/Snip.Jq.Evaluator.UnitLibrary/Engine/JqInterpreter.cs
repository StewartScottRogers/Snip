using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Paths;
using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Runs a jq syntax tree as generators: each node, given an input value and a scope, makes a
/// <see cref="JqGenerator{T}"/> that yields its outputs lazily and raises <see cref="JqError"/> for a jq error. The
/// nodes a jq recursion runs through (pipes, commas, <c>if</c>, calls, <c>try</c>, <c>label</c>) hand their
/// sub-generators to the driver rather than nest them, so a recursive generator or a call in tail position runs in
/// constant thread stack (ADR-0143). One method per kind of node, found through a table by node type.
/// </summary>
internal sealed partial class JqInterpreter
{
    private static readonly Dictionary<Type, Func<JqInterpreter, JqNode, JqValue, JqScope, JqGenerator<JqValue>>> Evaluators = new()
    {
        [typeof(JqIdentity)] = (_, _, input, _) => new JqSingleOutput<JqValue>(input),
        [typeof(JqRecurseAll)] = (_, _, input, _) => new JqEnumeratedOutputs<JqValue>(() => JqIndexing.RecurseAll(input)),
        [typeof(JqConstant)] = (_, node, _, _) => new JqSingleOutput<JqValue>(ConstantValue((JqConstant)node)),
        [typeof(Parser.Syntax.JqString)] = (interpreter, node, input, scope) => new JqEnumeratedOutputs<JqValue>(() => interpreter.EvaluateString((Parser.Syntax.JqString)node, input, scope)),
        [typeof(JqFormat)] = (interpreter, node, input, _) => new JqComputedOutput<JqValue>(() => interpreter.Format(((JqFormat)node).Name, input)),
        [typeof(Parser.Syntax.JqArray)] = (interpreter, node, input, scope) => new JqComputedOutput<JqValue>(() => interpreter.EvaluateArray((Parser.Syntax.JqArray)node, input, scope)),
        [typeof(Parser.Syntax.JqObject)] = (interpreter, node, input, scope) => new JqEnumeratedOutputs<JqValue>(() => interpreter.EvaluateObject((Parser.Syntax.JqObject)node, input, scope)),
        [typeof(JqLocation)] = (_, node, _, _) => new JqSingleOutput<JqValue>(LocationValue((JqLocation)node)),
        [typeof(JqVariable)] = (interpreter, node, _, scope) => new JqSingleOutput<JqValue>(interpreter.VariableValue((JqVariable)node, scope)),
        [typeof(JqIndex)] = (interpreter, node, input, scope) => interpreter.EvaluateIndex((JqIndex)node, input, scope),
        [typeof(JqSlice)] = (interpreter, node, input, scope) => interpreter.EvaluateSlice((JqSlice)node, input, scope),
        [typeof(JqIterate)] = (interpreter, node, input, scope) => interpreter.EvaluateIterate((JqIterate)node, input, scope),
        [typeof(JqPipe)] = (interpreter, node, input, scope) => interpreter.EvaluatePipe((JqPipe)node, input, scope),
        [typeof(JqComma)] = (interpreter, node, input, scope) => interpreter.EvaluateComma((JqComma)node, input, scope),
        [typeof(JqNegate)] = (interpreter, node, input, scope) => new JqMappedOutputs<JqValue, JqValue>(interpreter.Generate(((JqNegate)node).Operand, input, scope), JqArithmetic.Negate),
        [typeof(JqBinary)] = (interpreter, node, input, scope) => interpreter.EvaluateBinary((JqBinary)node, input, scope),
        [typeof(JqIf)] = (interpreter, node, input, scope) => interpreter.EvaluateIf((JqIf)node, input, scope),
        [typeof(JqTry)] = (interpreter, node, input, scope) => interpreter.EvaluateTry((JqTry)node, input, scope),
        [typeof(JqLabel)] = (interpreter, node, input, scope) => new JqDeferredGenerator<JqValue>(() => interpreter.EvaluateLabel((JqLabel)node, input, scope)),
        [typeof(JqBreak)] = (_, node, _, scope) => new JqComputedOutput<JqValue>(() => throw new JqError(scope.FindLabel(((JqBreak)node).Label))),
        [typeof(JqBind)] = (interpreter, node, input, scope) => interpreter.EvaluateBind((JqBind)node, input, scope),
        [typeof(JqReduce)] = (interpreter, node, input, scope) => new JqEnumeratedOutputs<JqValue>(() => interpreter.EvaluateReduce((JqReduce)node, input, scope)),
        [typeof(JqForeach)] = (interpreter, node, input, scope) => new JqEnumeratedOutputs<JqValue>(() => interpreter.EvaluateForeach((JqForeach)node, input, scope)),
        [typeof(JqFunctionScope)] = (interpreter, node, input, scope) => interpreter.EvaluateFunctionScope((JqFunctionScope)node, input, scope),
        [typeof(JqCall)] = (interpreter, node, input, scope) => new JqDeferredGenerator<JqValue>(() => interpreter.EvaluateCall((JqCall)node, input, scope)),
        [typeof(JqAssignment)] = (interpreter, node, input, scope) => new JqEnumeratedOutputs<JqValue>(() => interpreter.paths.EvaluateAssignment((JqAssignment)node, input, scope)),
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
    public IEnumerable<JqValue> Evaluate(JqNode node, JqValue input, JqScope scope) => JqDriver<JqValue>.Outputs(Generate(node, input, scope));

    /// <summary>
    /// Makes the generator of a node against an input in a scope; nothing is evaluated until a driver runs it.
    /// </summary>
    public JqGenerator<JqValue> Generate(JqNode node, JqValue input, JqScope scope)
    {
        return Evaluators.TryGetValue(node.GetType(), out Func<JqInterpreter, JqNode, JqValue, JqScope, JqGenerator<JqValue>>? evaluator)
            ? evaluator(this, node, input, scope)
            : new JqComputedOutput<JqValue>(() => throw new JqError($"{node} is not yet ported to snip json"));
    }

    private JqGenerator<JqValue> EvaluatePipe(JqPipe node, JqValue input, JqScope scope)
    {
        return new JqFlatMap<JqValue, JqValue>(Generate(node.Left, input, scope), value => Generate(node.Right, value, scope));
    }

    private JqConcatenation<JqValue> EvaluateComma(JqComma node, JqValue input, JqScope scope)
    {
        return new JqConcatenation<JqValue>(Generate(node.Left, input, scope), () => Generate(node.Right, input, scope));
    }

    private Func<JqGenerator<JqValue>> Generator(JqNode node, JqValue input, JqScope scope)
    {
        return () => Generate(node, input, scope);
    }
}
