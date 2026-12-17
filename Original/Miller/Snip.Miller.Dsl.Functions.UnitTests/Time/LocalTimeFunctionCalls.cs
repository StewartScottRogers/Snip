namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// Calls a local-time function through the registry with a fake zone database and local zone that
/// stand in for the Linux machine the expected values were measured on (mlr 6.24.0, local zone
/// America/Phoenix), so the answers are the same on every platform. Arguments are written as
/// <see cref="TimeFunctionCalls"/> writes them.
/// </summary>
internal static class LocalTimeFunctionCalls
{
    /// <summary>Calls <paramref name="name"/> with <c>TZ</c> unset.</summary>
    /// <param name="name">The function name.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The answer's output text, or <c>(absent)</c> or <c>(map)</c>.</returns>
    public static string Invoke(string name, params string[] arguments) => InvokeWithTz(null, name, arguments);

    /// <summary>Calls <paramref name="name"/> with <c>TZ</c> set to <paramref name="tz"/>.</summary>
    /// <param name="tz">The <c>TZ</c> value, or <see langword="null"/> for unset.</param>
    /// <param name="name">The function name.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The answer's output text, or <c>(absent)</c> or <c>(map)</c>.</returns>
    public static string InvokeWithTz(string? tz, string name, params string[] arguments)
    {
        MillerFunctionContext context = CreateContext(tz);
        MillerValue value = TimeFunctionCalls.InvokeValue(name, context, arguments);
        return value.Kind switch
        {
            MillerValueKind.Absent => "(absent)",
            MillerValueKind.Map => "(map)",
            _ => value.OutputText,
        };
    }

    /// <summary>Makes a context with the fake zones, the Phoenix local zone and <c>TZ</c> set to <paramref name="tz"/>.</summary>
    /// <param name="tz">The <c>TZ</c> value, or <see langword="null"/> for unset.</param>
    /// <returns>The context.</returns>
    public static MillerFunctionContext CreateContext(string? tz) =>
        new(new PhoenixTimeProvider(), new FixedTimeZoneLookup(), new FakeSystemRunner(), new FakeFileStatusReader())
        {
            TzEnvironmentValue = tz,
        };

    private sealed class PhoenixTimeProvider : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => FixedTimeZoneLookup.Phoenix;
    }
}
