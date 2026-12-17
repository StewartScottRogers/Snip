using System.Globalization;

namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// Calls a time function through the registry with arguments written compactly: <c>i:5</c> an int,
/// <c>f:1.5</c> a float, <c>s:abc</c> a string, <c>empty</c>, <c>absent</c>, <c>true</c> or <c>map</c>.
/// The answer is the value's output text, or <c>(absent)</c> or <c>(map)</c>.
/// </summary>
internal static class TimeFunctionCalls
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    public static string Invoke(string name, params string[] arguments) =>
        Describe(InvokeValue(name, CreateContext(TimeProvider.System), arguments));

    public static MillerValue InvokeValue(string name, MillerFunctionContext context, params string[] arguments)
    {
        MillerFunctionResolution resolution = Registry.Resolve(name, arguments.Length);
        Assert.AreEqual(MillerFunctionResolutionOutcome.Resolved, resolution.Outcome, name);
        MillerValue[] values = [.. arguments.Select(Parse)];
        return resolution.Implementation!(new MillerFunctionCall(name, values, context));
    }

    public static MillerFunctionContext CreateContext(TimeProvider timeProvider) =>
        new(timeProvider, new FakeTimeZoneLookup(), new FakeSystemRunner(), new FakeFileStatusReader());

    private static string Describe(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Absent => "(absent)",
        MillerValueKind.Map => "(map)",
        _ => value.OutputText,
    };

    private static MillerValue Parse(string argument) => argument switch
    {
        "empty" => MillerValue.Empty,
        "absent" => MillerValue.Absent,
        "true" => MillerValue.True,
        "map" => MillerValue.FromMap(new MillerMap()),
        _ when argument.StartsWith("i:", StringComparison.Ordinal) => MillerValue.FromInt(long.Parse(argument[2..], CultureInfo.InvariantCulture)),
        _ when argument.StartsWith("f:", StringComparison.Ordinal) => MillerValue.FromFloat(double.Parse(argument[2..], CultureInfo.InvariantCulture)),
        _ => MillerValue.FromString(argument[2..]),
    };
}
