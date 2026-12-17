namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>The clock functions read the context's <see cref="TimeProvider"/>; types as mlr 6.24.0's <c>typeof</c> gives them.</summary>
[TestClass]
public sealed class ClockFunctionsTests
{
    [TestMethod]
    public void SystemTime_Clock_GivesFloatSeconds()
    {
        MillerFunctionContext context = CreateContext(out _);

        MillerValue actual = TimeFunctionCalls.InvokeValue("systime", context);

        Assert.AreEqual(MillerValueKind.Float, actual.Kind);
        Assert.AreEqual("1500000000.25", actual.OutputText);
    }

    [TestMethod]
    public void SystemTimeInt_Clock_GivesWholeSeconds()
    {
        MillerFunctionContext context = CreateContext(out _);

        MillerValue actual = TimeFunctionCalls.InvokeValue("systimeint", context);

        Assert.AreEqual(MillerValueKind.Int, actual.Kind);
        Assert.AreEqual("1500000000", actual.OutputText);
    }

    [TestMethod]
    public void SystemNanoTime_Clock_GivesNanoseconds()
    {
        MillerFunctionContext context = CreateContext(out _);

        MillerValue actual = TimeFunctionCalls.InvokeValue("sysntime", context);

        Assert.AreEqual(MillerValueKind.Int, actual.Kind);
        Assert.AreEqual("1500000000250000000", actual.OutputText);
    }

    [TestMethod]
    public void UpTime_ClockAdvanced_GivesFloatSecondsSinceTheContextWasMade()
    {
        MillerFunctionContext context = CreateContext(out SteppingTimeProvider clock);
        clock.Advance(TimeSpan.FromMilliseconds(1500));

        MillerValue actual = TimeFunctionCalls.InvokeValue("uptime", context);

        Assert.AreEqual(MillerValueKind.Float, actual.Kind);
        Assert.AreEqual("1.5", actual.OutputText);
    }

    [TestMethod]
    public void UpNanoTime_ClockAdvanced_GivesNanosecondsSinceTheContextWasMade()
    {
        MillerFunctionContext context = CreateContext(out SteppingTimeProvider clock);
        clock.Advance(TimeSpan.FromMilliseconds(1500));

        MillerValue actual = TimeFunctionCalls.InvokeValue("upntime", context);

        Assert.AreEqual(MillerValueKind.Int, actual.Kind);
        Assert.AreEqual("1500000000", actual.OutputText);
    }

    [TestMethod]
    public void SystemTimeInt_BeforeTheEpoch_RoundsDown()
    {
        SteppingTimeProvider clock = new(DateTimeOffset.UnixEpoch.AddMilliseconds(-500));

        MillerValue actual = TimeFunctionCalls.InvokeValue("systimeint", TimeFunctionCalls.CreateContext(clock));

        Assert.AreEqual("-1", actual.OutputText);
    }

    private static MillerFunctionContext CreateContext(out SteppingTimeProvider clock)
    {
        clock = new SteppingTimeProvider(DateTimeOffset.FromUnixTimeMilliseconds(1_500_000_000_250));
        return TimeFunctionCalls.CreateContext(clock);
    }

    /// <summary>A clock that stands still until the test advances it.</summary>
    private sealed class SteppingTimeProvider(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset now = start;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override DateTimeOffset GetUtcNow() => this.now;

        public override long GetTimestamp() => this.now.UtcTicks;

        public void Advance(TimeSpan by) => this.now += by;
    }
}
