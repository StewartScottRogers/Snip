using Snip.Miller.Dsl.Functions.ArithmeticFunctions;

namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>Computes a stats function's answer from the elements of the array or map it was given.</summary>
/// <param name="elements">The array's elements, or the map's values in order.</param>
/// <param name="call">The call, for its context and any further arguments.</param>
/// <returns>The function's answer.</returns>
internal delegate MillerValue ElementsFunction(IReadOnlyList<MillerValue> elements, MillerFunctionCall call);

/// <summary>
/// What Miller's stats functions share (<c>pkg/bifs/stats.go</c>): the collection check that gives
/// absent for absent and <c>(error)</c> for any other non-collection, and Miller's own arithmetic.
/// </summary>
internal static class StatsCollection
{
    private static readonly MillerFunctionRegistry Arithmetic = CreateArithmetic();

    /// <summary>Wraps <paramref name="body"/> so it runs on the elements of the first argument when that is an array or a map.</summary>
    /// <param name="body">The function's work over the elements.</param>
    /// <returns>A function that gives absent for an absent argument and <c>(error)</c> for any other non-collection.</returns>
    public static MillerFunction OverElements(ElementsFunction body) => call =>
        TryGetElements(call.Arguments[0], out IReadOnlyList<MillerValue> elements, out MillerValue notCollection)
            ? body(elements, call)
            : notCollection;

    /// <summary>Gets an array's elements or a map's values, as Go's <c>check_collection</c> admits them.</summary>
    /// <param name="collection">The value to read.</param>
    /// <param name="elements">The elements, or an empty list when <paramref name="collection"/> is not a collection.</param>
    /// <param name="notCollection">What the function gives instead: absent for absent, otherwise <c>(error)</c>.</param>
    /// <returns><see langword="true"/> when <paramref name="collection"/> is an array or a map.</returns>
    public static bool TryGetElements(MillerValue collection, out IReadOnlyList<MillerValue> elements, out MillerValue notCollection)
    {
        notCollection = collection.Kind == MillerValueKind.Absent ? MillerValue.Absent : MillerValue.Error;
        elements = collection.Kind switch
        {
            MillerValueKind.Array => collection.ArrayValue,
            MillerValueKind.Map => [.. collection.MapValue.Select(field => field.Value)],
            _ => [],
        };
        return collection.Kind is MillerValueKind.Array or MillerValueKind.Map;
    }

    /// <summary>Adds two values with Miller's <c>+</c>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <param name="context">The calling function's context.</param>
    /// <returns>The sum as Miller's <c>+</c> gives it.</returns>
    public static MillerValue Plus(MillerValue left, MillerValue right, MillerFunctionContext context) => Apply("+", left, right, context);

    /// <summary>Subtracts two values with Miller's binary <c>-</c>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <param name="context">The calling function's context.</param>
    /// <returns>The difference as Miller's <c>-</c> gives it.</returns>
    public static MillerValue Minus(MillerValue left, MillerValue right, MillerFunctionContext context) => Apply("-", left, right, context);

    /// <summary>Multiplies two values with Miller's <c>*</c>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <param name="context">The calling function's context.</param>
    /// <returns>The product as Miller's <c>*</c> gives it.</returns>
    public static MillerValue Times(MillerValue left, MillerValue right, MillerFunctionContext context) => Apply("*", left, right, context);

    /// <summary>Divides two values with Miller's <c>/</c>.</summary>
    /// <param name="left">The dividend.</param>
    /// <param name="right">The divisor.</param>
    /// <param name="context">The calling function's context.</param>
    /// <returns>The quotient as Miller's <c>/</c> gives it: an int when exact, otherwise a float.</returns>
    public static MillerValue Divide(MillerValue left, MillerValue right, MillerFunctionContext context) => Apply("/", left, right, context);

    /// <summary>Reads an int or a float as a double, as Go's <c>GetNumericToFloatValue</c> does.</summary>
    /// <param name="value">The value to read.</param>
    /// <param name="number">The number, or 0 when <paramref name="value"/> is not numeric.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> is an int or a float.</returns>
    public static bool TryGetNumber(MillerValue value, out double number)
    {
        number = value.Kind switch
        {
            MillerValueKind.Int => value.IntValue,
            MillerValueKind.Float => value.FloatValue,
            _ => 0.0,
        };
        return value.IsNumeric;
    }

    /// <summary>
    /// Converts a double to an int as Go's <c>int(f)</c> does on amd64: truncation, with NaN and
    /// anything outside the 64-bit range giving the smallest int.
    /// </summary>
    /// <param name="value">The double to convert.</param>
    /// <returns>The truncated value, or <see cref="long.MinValue"/>.</returns>
    public static long ToGoInt(double value) =>
        value is >= -9.2233720368547758E18 and < 9.2233720368547758E18 ? (long)value : long.MinValue;

    private static MillerValue Apply(string name, MillerValue left, MillerValue right, MillerFunctionContext context) =>
        Arithmetic.Resolve(name, 2).Implementation!(new MillerFunctionCall(name, [left, right], context));

    private static MillerFunctionRegistry CreateArithmetic()
    {
        MillerFunctionRegistry registry = new();
        ArithmeticFunctionRegistrar.Register(registry);
        return registry;
    }
}
