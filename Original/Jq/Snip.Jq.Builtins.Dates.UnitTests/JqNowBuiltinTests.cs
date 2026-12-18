using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// <c>now</c>: the clock's seconds since the epoch to the microsecond, as jq's <c>gettimeofday</c> gives them
/// (jq-1.8.2: <c>now|type</c> is <c>"number"</c>).
/// </summary>
[TestClass]
public sealed class JqNowBuiltinTests
{
    [TestMethod]
    [DataRow(1425599621L, 5_000_000L, 1425599621.5)]
    [DataRow(1425599621L, 1_234_567L, 1425599621.123456)]
    [DataRow(0L, 0L, 0.0)]
    [DataRow(-2L, 5_000_000L, -1.5)]
    public void Invoke_FixedClock_GivesItsSecondsToTheMicrosecond(long seconds, long ticks, double expected)
    {
        DateTimeOffset instant = DateTimeOffset.UnixEpoch.AddSeconds(seconds).AddTicks(ticks);
        JqNowBuiltin now = new(new FixedClock(instant, FixedClock.Arizona));

        JqValue actual = now.Invoke(JqValue.Null, []);

        Assert.AreEqual(expected, ((JqNumber)actual).Value);
    }
}
