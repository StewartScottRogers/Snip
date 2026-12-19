namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// Hands funct values to a built-in function, as mlr 6.24.0's <c>hofs.go</c> calls back into the
/// program: each funct argument becomes a callback that calls the function it holds, and a
/// higher-order function's argument function must take as many arguments as Go's <c>getHOFSpace</c>
/// asks for an array or a map before any element is visited.
/// </summary>
internal static class DslFunctValueArguments
{
    // The argument function's arity each higher-order function needs, over an array and over a map.
    private static readonly Dictionary<string, (int ForArray, int ForMap)> NeededArities = new(StringComparer.Ordinal)
    {
        ["any"] = (1, 2),
        ["apply"] = (1, 2),
        ["every"] = (1, 2),
        ["select"] = (1, 2),
        ["fold"] = (2, 4),
        ["reduce"] = (2, 4),
        ["sort"] = (2, 4),
    };

    /// <summary>Gives the name of the first funct value among <paramref name="values"/>, as a <c>sort</c> comparator's failure names it.</summary>
    /// <param name="values">The arguments' values.</param>
    /// <returns>The name, or the empty string when no argument is a funct.</returns>
    public static string FirstFunctName(IReadOnlyList<MillerValue> values) =>
        values.FirstOrDefault(value => value.Kind == MillerValueKind.Function)?.OutputText ?? string.Empty;

    /// <summary>Stops, as Go's <c>getHOFSpace</c> does, when a higher-order function's argument function has the wrong arity for its collection.</summary>
    /// <param name="name">The built-in function's name.</param>
    /// <param name="values">The arguments' values.</param>
    /// <exception cref="MillerDslException">The argument function takes another number of arguments.</exception>
    public static void CheckArity(string name, IReadOnlyList<MillerValue> values)
    {
        if (NeededArity(name, values) is not int neededArity)
        {
            return;
        }

        DslUserFunction function = (DslUserFunction)values[1].FunctionValue;
        if (function.Parameters.Count != neededArity)
        {
            throw new MillerDslException(
                $"mlr: {name}: argument function \"{function.Name}\" has arity {function.Parameters.Count}; needed {neededArity} for {values[0].TypeName}.\n");
        }
    }

    // The arity a higher-order function needs of a funct second argument over an array or a map, or null for any other call.
    private static int? NeededArity(string name, IReadOnlyList<MillerValue> values)
    {
        if (!NeededArities.TryGetValue(name, out (int ForArray, int ForMap) needed) || values.Count < 2 || values[1].Kind != MillerValueKind.Function)
        {
            return null;
        }

        return values[0].Kind switch
        {
            MillerValueKind.Array => needed.ForArray,
            MillerValueKind.Map => needed.ForMap,
            _ => null,
        };
    }

    /// <summary>
    /// Makes the call of a built-in function: each funct argument is also a callback, and its place in the
    /// arguments holds the funct itself for the typing functions (which read its type) and absent for every
    /// other function, as the built-in library's contract asks.
    /// </summary>
    /// <param name="name">The built-in function's name.</param>
    /// <param name="values">The arguments' values.</param>
    /// <param name="keepsFunctValues">Whether the function is one of the typing class.</param>
    /// <param name="state">The program's state, which the callbacks run in.</param>
    /// <returns>The call.</returns>
    public static MillerFunctionCall ToCall(string name, MillerValue[] values, bool keepsFunctValues, DslState state)
    {
        Dictionary<int, MillerFunctionCallback> callbacks = [];
        MillerValue[] arguments = [.. values];
        for (int position = 0; position < values.Length; position++)
        {
            if (values[position].Kind == MillerValueKind.Function)
            {
                DslUserFunction function = (DslUserFunction)values[position].FunctionValue;
                callbacks[position] = callbackArguments => function.CallWithValues(state, callbackArguments);
                arguments[position] = keepsFunctValues ? values[position] : MillerValue.Absent;
            }
        }

        return new MillerFunctionCall(name, arguments, callbacks, state.Environment.FunctionContext);
    }
}
