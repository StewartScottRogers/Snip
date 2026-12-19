using Snip.Miller.Dsl.Evaluator.Runtime;
using Snip.Miller.Dsl.Functions.BooleanFunctions;
using Snip.Miller.Dsl.Functions.HigherOrderFunctions;
using Snip.Miller.Dsl.Functions.StringFunctions;
using Snip.Miller.Dsl.Functions.TypingFunctions;

namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>
/// Operators and function calls (Go's <c>BuildFunctionCallsiteNode</c>): the short-circuiting
/// operators, the dot operator, regex matches that keep their captures, built-in functions and the
/// program's own functions.
/// </summary>
internal sealed partial class DslCompiler
{
    /// <summary>The calls whose second argument, written as a string literal, is a regex kept as written (Go's <c>regexProtectPrePass</c>).</summary>
    private static readonly HashSet<string> RegexSecondArgumentCalls = new(StringComparer.Ordinal)
    {
        "=~", "!=~", "sub", "gsub", "regextract", "regextract_or_else",
    };

    /// <summary>The typing class (typeof, is_..., asserting_...), which reads a funct argument's type rather than seeing it as absent.</summary>
    private static readonly HashSet<string> TypingFunctionNames =
        [.. MillerFunctionNameTable.All.Where(descriptor => descriptor.Class == MillerFunctionClass.Typing).Select(descriptor => descriptor.Name)];

    private static readonly Dictionary<string, Func<DslEvaluable[], DslEvaluable>> ShortCircuitOperators = new(StringComparer.Ordinal)
    {
        ["&&"] = arguments => LogicalShortCircuit(arguments[0], arguments[1], decidingValue: false, LogicalFunctions.And),
        ["||"] = arguments => LogicalShortCircuit(arguments[0], arguments[1], decidingValue: true, LogicalFunctions.Or),
        ["??"] = arguments => CoalesceShortCircuit(arguments[0], arguments[1], value => value.Kind == MillerValueKind.Absent),
        ["???"] = arguments => CoalesceShortCircuit(arguments[0], arguments[1], value => value.Kind is MillerValueKind.Absent or MillerValueKind.Empty),
        ["?:"] = arguments => Ternary(arguments[0], arguments[1], arguments[2]),
    };

    private DslEvaluable CompileCall(DslNode node)
    {
        string name = node.NodeType == "DotOperator" ? "." : node.TokenText;
        name = name == "?" && node.Children.Count == 3 ? "?:" : name;
        if (name == ".")
        {
            return this.CompileDot(node);
        }

        bool protectsRegex = RegexSecondArgumentCalls.Contains(name);
        DslEvaluable[] arguments = [.. node.Children.Select((child, position) => this.CompileArgument(child, protectsRegex && position == 1))];
        return this.CompileCallOf(name, arguments);
    }

    private DslEvaluable CompileArgument(DslNode child, bool isRegex) =>
        isRegex && child.NodeType == "string_literal"
            ? DslLiterals.Constant(MillerValue.FromString(child.TokenText))
            : this.CompileExpression(child);

    /// <summary>Compiles a call of an operator or function on arguments already compiled (also for compound assignments).</summary>
    /// <param name="name">The operator or function name.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The evaluable.</returns>
    private DslEvaluable CompileCallOf(string name, DslEvaluable[] arguments)
    {
        if (ShortCircuitOperators.TryGetValue(name, out Func<DslEvaluable[], DslEvaluable>? shortCircuit))
        {
            return shortCircuit(arguments);
        }

        if (name is "=~" or "!=~")
        {
            return RegexMatch(arguments[0], arguments[1], name == "=~");
        }

        return this.CompileNamedCall(name, arguments);
    }

    private DslEvaluable CompileNamedCall(string name, DslEvaluable[] arguments)
    {
        MillerFunctionResolution resolution = this.environment.Functions.Resolve(name, arguments.Length);
        return resolution.Outcome switch
        {
            MillerFunctionResolutionOutcome.Resolved => BuiltinCall(name, resolution.Implementation!, arguments),
            MillerFunctionResolutionOutcome.WrongArgumentCount => throw new MillerDslException(resolution.Message + "\n"),
            _ => this.UserFunctionCall(name, arguments),
        };
    }

    private DslEvaluable CompileDot(DslNode node)
    {
        DslEvaluable left = this.CompileExpression(node.Children[0]);
        DslEvaluable right = this.CompileExpression(node.Children[1]);
        string key = node.Children[1].TokenText;
        MillerFunction dot = this.environment.Functions.Resolve(".", 2).Implementation!;
        return state =>
        {
            MillerValue leftValue = left(state);
            return leftValue.Kind == MillerValueKind.Map
                ? FoundOrAbsentRead(state, leftValue.MapValue.Get(key), "map access [" + key + "]")
                : dot(new MillerFunctionCall(".", [leftValue, right(state)], this.environment.FunctionContext));
        };
    }

    private static DslEvaluable LogicalShortCircuit(DslEvaluable left, DslEvaluable right, bool decidingValue, Func<MillerValue, MillerValue, MillerValue> combine) =>
        state =>
        {
            MillerValue leftValue = left(state);
            bool decided = leftValue.Kind == MillerValueKind.Error
                || (leftValue.Kind == MillerValueKind.Boolean && leftValue.BooleanValue == decidingValue);
            return decided ? leftValue : combine(leftValue, right(state));
        };

    private static DslEvaluable CoalesceShortCircuit(DslEvaluable left, DslEvaluable right, Func<MillerValue, bool> isMissing) =>
        state =>
        {
            MillerValue leftValue = left(state);
            return isMissing(leftValue) ? right(state) : leftValue;
        };

    private static DslEvaluable Ternary(DslEvaluable condition, DslEvaluable whenTrue, DslEvaluable whenFalse) =>
        state =>
        {
            MillerValue conditionValue = condition(state);
            if (conditionValue.Kind != MillerValueKind.Boolean)
            {
                return MillerValue.Error;
            }

            return conditionValue.BooleanValue ? whenTrue(state) : whenFalse(state);
        };

    private static DslEvaluable RegexMatch(DslEvaluable input, DslEvaluable regex, bool matches) =>
        state =>
        {
            MillerValue inputValue = input(state);
            MillerValue regexValue = regex(state);
            MillerRegexMatchResult result = StopOnFunctionFailure(
                state,
                () => matches ? RegexMatchFunctions.Match(inputValue, regexValue) : RegexMatchFunctions.DoesNotMatch(inputValue, regexValue));
            state.SetCaptures(result.Captures);
            return result.Value;
        };

    private static DslEvaluable BuiltinCall(string name, MillerFunction implementation, DslEvaluable[] arguments)
    {
        bool keepsFunctValues = TypingFunctionNames.Contains(name);
        return state =>
        {
            MillerValue[] values = [.. arguments.Select(argument => argument(state))];
            DslFunctValueArguments.CheckArity(name, values);
            MillerFunctionCall call = DslFunctValueArguments.ToCall(name, values, keepsFunctValues, state);
            return StopOnFunctionFailure(state, () => implementation(call), DslFunctValueArguments.FirstFunctName(values));
        };
    }

    // Go's UDFCallsite: a named function first, else a local holding a funct value.
    private DslEvaluable UserFunctionCall(string name, DslEvaluable[] arguments)
    {
        this.functionCallsites.Add((name, arguments.Length));
        return state =>
        {
            if (this.Program.Functions.TryGetValue(name, out DslUserFunction? function))
            {
                return function.Call(state, arguments);
            }

            return state.Locals.Get(name) is { Kind: MillerValueKind.Function } local
                ? ((DslUserFunction)local.FunctionValue).CallThroughValue(state, arguments)
                : throw MillerDslException.ForMessage("function name not found: " + name);
        };
    }

    /// <summary>Runs a built-in function, turning the failures that make Miller exit into <see cref="MillerDslException"/>.</summary>
    /// <typeparam name="T">What the function gives.</typeparam>
    /// <param name="state">The program's state, for the record position a type assertion names.</param>
    /// <param name="run">Runs the function.</param>
    /// <param name="callbackName">The name of the funct value passed to the function, which a <c>sort</c> comparator's failure names.</param>
    /// <returns>What the function gave.</returns>
    private static T StopOnFunctionFailure<T>(DslState state, Func<T> run, string callbackName = "")
    {
        try
        {
            return run();
        }
        catch (MillerTypeAssertionException exception)
        {
            RecordContext context = state.Context;
            throw new MillerDslException(exception.DescribeFailure(context.RecordNumber, context.FileRecordNumber, context.FileName) + "\n", exception);
        }
        catch (HigherOrderFunctionException exception)
        {
            throw new MillerDslException(exception.DescribeFor(callbackName) + "\n", exception);
        }
        catch (Exception exception) when (exception is MillerRegexParseException or MillerRegexException)
        {
            throw new MillerDslException(exception.Message + "\n", exception);
        }
    }
}
