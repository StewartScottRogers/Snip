namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>
/// Calls a higher-order function through the registry, with a C# lambda standing in for the function
/// literal the evaluator would pass, and builds the values the calls take.
/// </summary>
internal static class HigherOrderCalls
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    private static readonly MillerFunctionContext Context =
        new(TimeProvider.System, new FakeTimeZoneLookup(), new FakeSystemRunner(), new FakeFileStatusReader());

    /// <summary>Calls <paramref name="name"/> with plain arguments and prints the result as <c>print</c> does.</summary>
    public static string Print(string name, params MillerValue[] arguments) =>
        Show(Call(name, arguments, new Dictionary<int, MillerFunctionCallback>()));

    /// <summary>Calls <paramref name="name"/> with <paramref name="callback"/> as its second argument and prints the result.</summary>
    public static string PrintWith(string name, MillerValue first, MillerFunctionCallback callback, params MillerValue[] rest) =>
        Show(CallWith(name, first, callback, rest));

    /// <summary>Calls <paramref name="name"/> with <paramref name="callback"/> as its second argument.</summary>
    public static MillerValue CallWith(string name, MillerValue first, MillerFunctionCallback callback, params MillerValue[] rest) =>
        Call(name, [first, MillerValue.Absent, .. rest], new Dictionary<int, MillerFunctionCallback> { [1] = callback });

    /// <summary>Returns the message of the <see cref="HigherOrderFunctionException"/> the action throws.</summary>
    public static string FailureOf(Func<object> action)
    {
        HigherOrderFunctionException exception = Assert.ThrowsExactly<HigherOrderFunctionException>(action);
        return exception.DescribeFor("function-literal-000001");
    }

    /// <summary>Prints a value as Miller's <c>print</c> does: absent as an empty line.</summary>
    public static string Show(MillerValue value) =>
        value.Kind == MillerValueKind.Absent ? string.Empty : MillerValueText.Describe(value);

    public static MillerValue I(long value) => MillerValue.FromInt(value);

    public static MillerValue F(double value) => MillerValue.FromFloat(value);

    public static MillerValue S(string value) => MillerValue.FromString(value);

    public static MillerValue Ints(params long[] values) => MillerValue.FromArray([.. values.Select(MillerValue.FromInt)]);

    public static MillerValue Strings(params string[] values) => MillerValue.FromArray([.. values.Select(MillerValue.FromString)]);

    public static MillerValue Array(params MillerValue[] values) => MillerValue.FromArray(values);

    public static MillerValue Map(params (string Key, MillerValue Value)[] entries)
    {
        MillerMap map = new();
        foreach ((string key, MillerValue value) in entries)
        {
            map.Put(key, value);
        }

        return MillerValue.FromMap(map);
    }

    /// <summary>Joins lines with a newline, for Miller's multi-line JSON.</summary>
    public static string Lines(params string[] lines) => string.Join('\n', lines);

    private static MillerValue Call(string name, MillerValue[] arguments, Dictionary<int, MillerFunctionCallback> callbacks)
    {
        MillerFunctionResolution resolution = Registry.Resolve(name, arguments.Length);
        Assert.AreEqual(MillerFunctionResolutionOutcome.Resolved, resolution.Outcome, name);
        return resolution.Implementation!(new MillerFunctionCall(name, arguments, callbacks, Context));
    }
}
