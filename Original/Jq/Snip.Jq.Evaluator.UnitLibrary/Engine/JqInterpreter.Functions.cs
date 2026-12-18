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
    private static readonly Dictionary<(string Name, int Arity), Func<JqInterpreter, JqCall, JqValue, JqScope, IEnumerable<JqValue>>> Intrinsics = new()
    {
        [("empty", 0)] = (_, _, _, _) => [],
        [("error", 0)] = (_, _, input, _) => throw new JqError(input),
        [("error", 1)] = (interpreter, call, input, scope) => interpreter.Evaluate(call.Arguments[0], input, scope).Select<JqValue, JqValue>(message => throw new JqError(message)),
        [("input", 0)] = (interpreter, _, _, _) => [interpreter.ReadInput()],
        [("inputs", 0)] = (interpreter, _, _, _) => interpreter.ReadInputs(),
        [("path", 1)] = (interpreter, call, input, scope) => interpreter.paths.EvaluatePath(call.Arguments[0], input, scope),
        [("getpath", 1)] = (interpreter, call, input, scope) => interpreter.paths.EvaluateGetPath(call.Arguments[0], input, scope),
        [("range", 2)] = (interpreter, call, input, scope) => interpreter.EvaluateRange(call, input, scope),
        [("debug", 1)] = (interpreter, call, input, scope) => interpreter.DebugEach(call.Arguments[0], input, scope),
        [("last", 1)] = (interpreter, call, input, scope) => LastOf(interpreter.Evaluate(call.Arguments[0], input, scope)),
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

    private IEnumerable<JqValue> EvaluateFunctionScope(JqFunctionScope node, JqValue input, JqScope scope)
    {
        return Evaluate(node.Body, input, Define(node.Definition, scope));
    }

    private IEnumerable<JqValue> EvaluateCall(JqCall call, JqValue input, JqScope scope)
    {
        int arity = call.Arguments.Count;
        if (scope.TryFindFunction(call.Name, arity, out JqClosure? closure))
        {
            return Invoke(closure, call.Arguments, input, scope);
        }

        if (Intrinsics.TryGetValue((call.Name, arity), out Func<JqInterpreter, JqCall, JqValue, JqScope, IEnumerable<JqValue>>? intrinsic))
        {
            return intrinsic(this, call, input, scope);
        }

        catalogue.TryFind(call.Name, arity, out IJqBuiltin? builtin);
        return JqGenerators.Combinations([.. call.Arguments.Select(argument => Generator(argument, input, scope))])
            .Select(arguments => builtin!.Invoke(input, arguments));
    }

    private IEnumerable<JqValue> Invoke(JqClosure closure, IReadOnlyList<JqNode> arguments, JqValue input, JqScope callerScope)
    {
        return BindArguments(closure, arguments, input, callerScope).SelectMany(bound => Evaluate(closure.Body, input, bound));
    }

    /// <summary>
    /// Gets the scopes a call to a jq function runs its body in: filter parameters bound to the arguments as closures
    /// over the caller's scope, and one scope per combination of the value parameters' outputs.
    /// </summary>
    public IEnumerable<JqScope> BindArguments(JqClosure closure, IReadOnlyList<JqNode> arguments, JqValue input, JqScope callerScope)
    {
        JqScope scope = closure.Scope;
        for (int index = 0; index < arguments.Count; index++)
        {
            scope = scope.WithFunction(closure.Parameters[index].Name, 0, new JqClosure([], arguments[index], callerScope));
        }

        return BindValueParameters(closure, arguments, 0, input, callerScope, scope);
    }

    private IEnumerable<JqScope> BindValueParameters(JqClosure closure, IReadOnlyList<JqNode> arguments, int index, JqValue input, JqScope callerScope, JqScope scope)
    {
        if (index == arguments.Count)
        {
            return [scope];
        }

        JqParameter parameter = closure.Parameters[index];
        IEnumerable<JqScope> bound = parameter.IsValue
            ? Evaluate(arguments[index], input, callerScope).Select(value => scope.WithVariable(parameter.Name, value))
            : [scope];
        return bound.SelectMany(next => BindValueParameters(closure, arguments, index + 1, input, callerScope, next));
    }

    // builtin.c's bytecoded range/2: for each start (outer), each end, then start, start + 1, ... while below end.
    private IEnumerable<JqValue> EvaluateRange(JqCall call, JqValue input, JqScope scope)
    {
        return Evaluate(call.Arguments[0], input, scope)
            .SelectMany(start => Evaluate(call.Arguments[1], input, scope).SelectMany(end => JqRange.Count(start, end)));
    }

    // builtin.jq's `def debug(msgs): (msgs | debug | empty), .;`: every message to debug/0 first, then the input once.
    private IEnumerable<JqValue> DebugEach(JqNode messages, JqValue input, JqScope scope)
    {
        IJqBuiltin debug = catalogue.TryFind("debug", 0, out IJqBuiltin? found) ? found : throw new JqError("debug/0 is not defined");
        foreach (JqValue message in Evaluate(messages, input, scope))
        {
            debug.Invoke(message, []);
        }

        yield return input;
    }

    // builtin.c's bytecoded last/1: the generator's last output, or none when it has none. Its result is a stored
    // value, so path mode finds it an invalid path, as jq-1.8.2 does.
    private static IEnumerable<JqValue> LastOf(IEnumerable<JqValue> outputs)
    {
        JqValue? last = null;
        foreach (JqValue output in outputs)
        {
            last = output;
        }

        if (last is not null)
        {
            yield return last;
        }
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
