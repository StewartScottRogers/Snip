using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Core;
using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Function definitions and calls: a call reaches the innermost jq definition in sight, then the engine's own
/// intrinsics, then the catalogue's builtins.
/// </summary>
internal sealed partial class JqInterpreter
{
    // Each is made when the call first runs (EvaluateCall runs in a deferred generator), so it may evaluate at once.
    private static readonly Dictionary<(string Name, int Arity), Func<JqInterpreter, JqCall, JqValue, JqScope, JqGenerator<JqValue>>> Intrinsics = new()
    {
        [("empty", 0)] = (_, _, _, _) => JqNoOutputs<JqValue>.Instance,
        [("error", 0)] = (_, _, input, _) => throw new JqError(input),
        [("error", 1)] = (interpreter, call, input, scope) => new JqMappedOutputs<JqValue, JqValue>(interpreter.Generate(call.Arguments[0], input, scope), message => throw new JqError(message)),
        [("input", 0)] = (interpreter, _, _, _) => new JqSingleOutput<JqValue>(interpreter.ReadInput()),
        [("inputs", 0)] = (interpreter, _, _, _) => new JqEnumeratedOutputs<JqValue>(interpreter.ReadInputs),
        [("path", 1)] = (interpreter, call, input, scope) => interpreter.paths.EvaluatePath(call.Arguments[0], input, scope),
        [("getpath", 1)] = (interpreter, call, input, scope) => interpreter.paths.EvaluateGetPath(call.Arguments[0], input, scope),
        [("range", 2)] = (interpreter, call, input, scope) => interpreter.EvaluateRange(call, input, scope),
        [("debug", 1)] = (interpreter, call, input, scope) => interpreter.DebugEach(call.Arguments[0], input, scope),
        [("last", 1)] = (interpreter, call, input, scope) => LastOf(interpreter.Generate(call.Arguments[0], input, scope)),
    };

    /// <summary>
    /// Gets whether the engine itself defines a function, so compilation can accept a call to it.
    /// </summary>
    public static bool IsIntrinsic(string name, int arity) => Intrinsics.ContainsKey((name, arity));

    /// <summary>
    /// Gets a scope with a function defined in it, the function's own scope included so it can call itself.
    /// </summary>
    public static JqScope Define(JqFunctionDefinition definition, JqScope scope)
    {
        JqClosure closure = new(definition.Parameters, definition.Body, scope);
        JqScope defined = scope.WithFunction(definition.Name, definition.Parameters.Count, closure);
        closure.Scope = defined;
        return defined;
    }

    private JqGenerator<JqValue> EvaluateFunctionScope(JqFunctionScope node, JqValue input, JqScope scope)
    {
        return Generate(node.Body, input, Define(node.Definition, scope));
    }

    private JqGenerator<JqValue> EvaluateCall(JqCall call, JqValue input, JqScope scope)
    {
        int arity = call.Arguments.Count;
        if (scope.TryFindFunction(call.Name, arity, out JqClosure? closure))
        {
            return new JqFlatMap<JqScope, JqValue>(BindArguments(closure, call.Arguments, input, scope), bound => Generate(closure.Body, input, bound));
        }

        if (Intrinsics.TryGetValue((call.Name, arity), out Func<JqInterpreter, JqCall, JqValue, JqScope, JqGenerator<JqValue>>? intrinsic))
        {
            return intrinsic(this, call, input, scope);
        }

        catalogue.TryFind(call.Name, arity, out IJqBuiltin? builtin);
        return new JqMappedOutputs<JqValue[], JqValue>(
            new JqCombinationOutputs([.. call.Arguments.Select(argument => Generator(argument, input, scope))]),
            arguments => builtin!.Invoke(input, arguments, Cancellation));
    }

    /// <summary>
    /// Gets the scopes a call to a jq function runs its body in: filter parameters bound to the arguments as closures
    /// over the caller's scope, and one scope per combination of the value parameters' outputs, the first varying
    /// slowest. With no value parameters there is one scope, known to be the last, so the body runs in tail position.
    /// </summary>
    public JqGenerator<JqScope> BindArguments(JqClosure closure, IReadOnlyList<JqNode> arguments, JqValue input, JqScope callerScope)
    {
        JqScope scope = closure.Scope;
        for (int index = 0; index < arguments.Count; index++)
        {
            scope = scope.WithFunction(closure.Parameters[index].Name, 0, new JqClosure([], arguments[index], callerScope));
        }

        return BindValueParameters(closure, arguments, 0, input, callerScope, scope);
    }

    private JqGenerator<JqScope> BindValueParameters(JqClosure closure, IReadOnlyList<JqNode> arguments, int index, JqValue input, JqScope callerScope, JqScope scope)
    {
        while (index < arguments.Count && !closure.Parameters[index].IsValue)
        {
            index++;
        }

        if (index == arguments.Count)
        {
            return new JqSingleOutput<JqScope>(scope);
        }

        JqParameter parameter = closure.Parameters[index];
        return new JqFlatMap<JqValue, JqScope>(
            Generate(arguments[index], input, callerScope),
            value => BindValueParameters(closure, arguments, index + 1, input, callerScope, scope.WithVariable(parameter.Name, value)));
    }

    // builtin.c's bytecoded range/2: for each start (outer), each end, then start, start + 1, ... while below end.
    private JqFlatMap<JqValue, JqValue> EvaluateRange(JqCall call, JqValue input, JqScope scope)
    {
        return new JqFlatMap<JqValue, JqValue>(
            Generate(call.Arguments[0], input, scope),
            start => new JqFlatMap<JqValue, JqValue>(
                Generate(call.Arguments[1], input, scope),
                end => new JqEnumeratedOutputs<JqValue>(() => JqRange.Count(start, end))));
    }

    // builtin.jq's `def debug(msgs): (msgs | debug | empty), .;`: every message to debug/0 first, then the input once.
    private JqDrainedOutputs<JqValue, JqValue> DebugEach(JqNode messages, JqValue input, JqScope scope)
    {
        IJqBuiltin debug = catalogue.TryFind("debug", 0, out IJqBuiltin? found) ? found : throw new JqError("debug/0 is not defined");
        return new JqDrainedOutputs<JqValue, JqValue>(
            Generate(messages, input, scope),
            message => debug.Invoke(message, []),
            () => new JqSingleOutput<JqValue>(input));
    }

    // builtin.c's bytecoded last/1: the generator's last output, or none when it has none. Its result is a stored
    // value, so path mode finds it an invalid path, as jq-1.8.2 does.
    private static JqDrainedOutputs<JqValue, JqValue> LastOf(JqGenerator<JqValue> outputs)
    {
        JqValue? last = null;
        return new JqDrainedOutputs<JqValue, JqValue>(
            outputs,
            output => last = output,
            () => last is null ? JqNoOutputs<JqValue>.Instance : new JqSingleOutput<JqValue>(last));
    }

    private JqValue ReadInput()
    {
        return context.Inputs.TryReadNext(out JqValue? value) ? value : throw new JqError("break");
    }

    private IEnumerable<JqValue> ReadInputs()
    {
        while (context.Inputs.TryReadNext(out JqValue? value))
        {
            yield return value;
        }
    }
}
