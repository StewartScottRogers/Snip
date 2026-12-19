using Snip.Csvkit.Agate.Aggregations;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Aggregations;

/// <summary><c>timedelta</c> arithmetic from CPython 3.14's <c>Lib/_pydatetime.py</c>.</summary>
[TestClass]
public sealed class PythonTimeDeltaArithmeticTests
{
    [TestMethod]
    public void Add_FieldsOverflowingTheirRange_Normalizes()
    {
        PythonTimeDelta sum = PythonTimeDeltaArithmetic.Add(new PythonTimeDelta(0, 86399, 999999), new PythonTimeDelta(0, 0, 1));

        Assert.AreEqual("1 day, 0:00:00", sum.ToString());
    }

    [TestMethod]
    public void Add_PastTheLargestTimeDelta_RaisesOverflowError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonTimeDeltaArithmetic.Add(new PythonTimeDelta(999999999, 0, 0), new PythonTimeDelta(1, 0, 0)));

        Assert.AreEqual("OverflowError", error.TypeName);
    }

    [TestMethod]
    [DataRow(0, 0, 3, 2, "0:00:00.000002", DisplayName = "1.5 microseconds: a tie rounds to even 2")]
    [DataRow(0, 0, 5, 2, "0:00:00.000002", DisplayName = "2.5 microseconds: a tie rounds to even 2")]
    [DataRow(0, 0, 7, 4, "0:00:00.000002", DisplayName = "1.75 microseconds round up")]
    [DataRow(0, 0, 5, 4, "0:00:00.000001", DisplayName = "1.25 microseconds round down")]
    [DataRow(-1, 0, 0, 3, "-1 day, 16:00:00", DisplayName = "A negative timedelta divides by floor")]
    [DataRow(3, 0, 0, 2, "1 day, 12:00:00", DisplayName = "Days")]
    public void Divide_ByInteger_RoundsMicrosecondsHalfToEven(int days, int seconds, int microseconds, int divisor, string expected)
    {
        Assert.AreEqual(expected, PythonTimeDeltaArithmetic.Divide(new PythonTimeDelta(days, seconds, microseconds), divisor).ToString());
    }

    [TestMethod]
    [DataRow(-1, 0, 1, -86399.999999, DisplayName = "A negative timedelta")]
    [DataRow(0, 90, 0, 90.0, DisplayName = "Whole seconds")]
    [DataRow(999999999, 86399, 999999, 86399999999999.999999, DisplayName = "The largest, rounded to a float")]
    public void TotalSeconds_TimeDelta_IsTheCorrectlyRoundedFloat(int days, int seconds, int microseconds, double expected)
    {
        Assert.AreEqual(expected, PythonTimeDeltaArithmetic.TotalSeconds(new PythonTimeDelta(days, seconds, microseconds)));
    }
}
