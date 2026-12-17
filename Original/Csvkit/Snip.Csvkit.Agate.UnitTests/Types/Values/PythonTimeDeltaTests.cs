using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Types.Values;

/// <summary>Pins CPython 3.14's <c>Lib/_pydatetime.py</c> <c>timedelta.__new__</c> normalisation and <c>timedelta.__str__</c>.</summary>
[TestClass]
public sealed class PythonTimeDeltaTests
{
    /// <summary>
    /// <c>timedelta.__new__</c> normalises seconds into [0, 86399] and microseconds into [0, 999999]; <c>__str__</c>
    /// writes <c>"%d day%s, "</c> when there are days and <c>".%06d"</c> when there are microseconds.
    /// </summary>
    [TestMethod]
    [DataRow(0L, 0L, 0L, "0:00:00")]
    [DataRow(1L, 3661L, 5L, "1 day, 1:01:01.000005")]
    [DataRow(2L, 0L, 0L, "2 days, 0:00:00")]
    [DataRow(0L, 90061L, 0L, "1 day, 1:01:01")]
    [DataRow(0L, 0L, -1L, "-1 day, 23:59:59.999999")]
    [DataRow(-2L, 0L, 0L, "-2 days, 0:00:00")]
    [DataRow(0L, 36000L, 0L, "10:00:00")]
    public void ToString_Values_WritesDaysAndClock(long days, long seconds, long microseconds, string expected)
    {
        Assert.AreEqual(expected, new PythonTimeDelta(days, seconds, microseconds).ToString());
    }

    [TestMethod]
    public void Constructor_Negative_KeepsTheSignInDays()
    {
        PythonTimeDelta value = new(0, 0, -1);

        Assert.AreEqual(-1L, value.Days);
        Assert.AreEqual(86399, value.Seconds);
        Assert.AreEqual(999999, value.Microseconds);
    }

    /// <summary><c>timedelta.__new__</c> raises <c>OverflowError</c> past 999999999 days.</summary>
    [TestMethod]
    public void Constructor_PastMaximumDays_RaisesOverflowError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => new PythonTimeDelta(1_000_000_000, 0, 0));

        Assert.AreEqual("OverflowError", error.TypeName);
        Assert.AreEqual("days=1000000000; must have magnitude <= 999999999", error.Message);
    }
}
