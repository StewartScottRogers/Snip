namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// Miller's <c>systime</c>, <c>systimeint</c>, <c>sysntime</c>, <c>uptime</c> and <c>upntime</c>, which read
/// the context's clock.
/// </summary>
internal static class ClockFunctions
{
    /// <summary><c>systime()</c>: float seconds since the epoch.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The float seconds.</returns>
    public static MillerValue SystemTime(MillerFunctionCall call) => MillerValue.FromFloat(TicksSinceEpoch(call) / (double)TimeSpan.TicksPerSecond);

    /// <summary><c>systimeint()</c>: whole seconds since the epoch.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The int seconds.</returns>
    public static MillerValue SystemTimeInt(MillerFunctionCall call) =>
        MillerValue.FromInt(MillerUtcTime.FloorDivide(TicksSinceEpoch(call), TimeSpan.TicksPerSecond));

    /// <summary><c>sysntime()</c>: nanoseconds since the epoch.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The int nanoseconds.</returns>
    public static MillerValue SystemNanoTime(MillerFunctionCall call) => MillerValue.FromInt(TicksSinceEpoch(call) * TimeSpan.NanosecondsPerTick);

    /// <summary><c>uptime()</c>: float seconds since the program started.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The float seconds.</returns>
    public static MillerValue UpTime(MillerFunctionCall call) => MillerValue.FromFloat(Elapsed(call).TotalSeconds);

    /// <summary><c>upntime()</c>: nanoseconds since the program started.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The int nanoseconds.</returns>
    public static MillerValue UpNanoTime(MillerFunctionCall call) => MillerValue.FromInt(Elapsed(call).Ticks * TimeSpan.NanosecondsPerTick);

    private static long TicksSinceEpoch(MillerFunctionCall call) => call.Context.TimeProvider.GetUtcNow().UtcTicks - DateTime.UnixEpoch.Ticks;

    private static TimeSpan Elapsed(MillerFunctionCall call) => call.Context.TimeProvider.GetElapsedTime(call.Context.StartTimestamp);
}
