namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>
/// The checks Miller's higher-order functions make on their function-literal argument and on what it
/// returns (Miller's <c>pkg/dsl/cst/hofs.go</c>), each failing as mlr 6.24.0 does, with exit 1.
/// </summary>
internal static class HigherOrderArguments
{
    /// <summary>Gets the function literal passed second, or stops as Miller's <c>isFunctionOrDie</c> does.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The function literal.</returns>
    public static MillerFunctionCallback RequireCallback(MillerFunctionCall call) =>
        call.TryGetCallback(1, out MillerFunctionCallback? callback)
            ? callback
            : throw new HigherOrderFunctionException($"mlr: {call.Name}: second argument must be a function; got {TypeName(call.Arguments[1])}.");

    /// <summary>Gets a predicate's boolean answer, or stops on any other value.</summary>
    /// <param name="returned">What the function literal returned.</param>
    /// <param name="functionName">The higher-order function's name.</param>
    /// <returns>The boolean.</returns>
    public static bool RequireBoolean(MillerValue returned, string functionName) =>
        returned.Kind == MillerValueKind.Boolean
            ? returned.BooleanValue
            : throw new HigherOrderFunctionException($"mlr: {functionName}: function returned non-boolean \"{MillerValueText.Describe(returned)}\".");

    /// <summary>
    /// Checks that a function literal over an array returned a value. Miller names <c>apply</c> in the
    /// message for <c>reduce</c> and <c>fold</c> too, so callers pass the name Miller prints.
    /// </summary>
    /// <param name="returned">What the function literal returned.</param>
    /// <param name="functionName">The name Miller prints.</param>
    /// <returns><paramref name="returned"/>.</returns>
    public static MillerValue RequireValue(MillerValue returned, string functionName) =>
        returned.Kind == MillerValueKind.Absent
            ? throw Die(functionName, "second-argument function must return a value", returned)
            : returned;

    /// <summary>Checks that a function literal over a map returned a single-entry map.</summary>
    /// <param name="returned">What the function literal returned.</param>
    /// <param name="functionName">The name Miller prints.</param>
    /// <returns>The single-entry map.</returns>
    public static MillerMap RequireReturnedPair(MillerValue returned, string functionName) =>
        RequirePair(returned, functionName, "second-argument function must return single-element map");

    /// <summary>Checks that <c>fold</c>'s starting accumulator over a map is a single-entry map.</summary>
    /// <param name="accumulator">The starting accumulator.</param>
    /// <returns>The single-entry map.</returns>
    public static MillerMap RequireAccumulatorPair(MillerValue accumulator) =>
        RequirePair(accumulator, "reduce", "accumulator value must be a single-element map");

    /// <summary>Gets the type name Miller's <c>GetTypeName</c> gives, which calls a boolean <c>bool</c>.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The type name.</returns>
    public static string TypeName(MillerValue value) =>
        value.Kind == MillerValueKind.Boolean ? "bool" : value.TypeName;

    /// <summary>Makes the key-and-value arguments Miller passes a function literal for one map entry.</summary>
    /// <param name="key">The entry's key.</param>
    /// <param name="value">The entry's value.</param>
    /// <returns>The two arguments.</returns>
    public static MillerValue[] EntryArguments(string key, MillerValue value) => [MillerValue.FromString(key), value];

    private static MillerMap RequirePair(MillerValue value, string functionName, string message) =>
        value.Kind == MillerValueKind.Map && value.MapValue.Count == 1
            ? value.MapValue
            : throw Die(functionName, message, value);

    private static HigherOrderFunctionException Die(string functionName, string message, MillerValue value) =>
        new($"mlr: {functionName}: {message}; got \"{MillerValueText.Describe(value)}\".");
}
