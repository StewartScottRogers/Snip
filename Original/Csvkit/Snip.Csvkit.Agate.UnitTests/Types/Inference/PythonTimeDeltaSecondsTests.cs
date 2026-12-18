using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.TimeParse;

namespace Snip.Csvkit.Agate.UnitTests.Types.Inference;

/// <summary>
/// Pins CPython 3.14's <c>timedelta(seconds=...)</c> (<c>Modules/_datetimemodule.c</c>: <c>delta_new</c>,
/// <c>accum</c>, <c>microseconds_to_delta_ex</c>, <c>new_delta_ex</c>).
/// </summary>
[TestClass]
public sealed class PythonTimeDeltaSecondsTests
{
    /// <summary><c>accum</c> for an <c>int</c>: <c>seconds * 1000000</c>, floor-divided into days, seconds and microseconds.</summary>
    [TestMethod]
    [DataRow(84L, "0:01:24")]
    [DataRow(90061L, "1 day, 1:01:01")]
    [DataRow(-1L, "-1 day, 23:59:59")]
    public void FromSeconds_Integer_NormalisesTheTotal(long seconds, string expected)
    {
        Assert.AreEqual(expected, PythonTimeDeltaSeconds.FromSeconds(PyTimeParseSeconds.FromInteger(seconds)).ToString());
    }

    /// <summary>
    /// <c>accum</c> for a <c>float</c>: <c>modf</c> splits it and the fraction's whole microseconds are added;
    /// <c>delta_new</c> rounds what is left over half away from zero, but exactly halfway so the total is even.
    /// </summary>
    [TestMethod]
    [DataRow(1.5, "0:00:01.500000")]
    [DataRow(-1.5, "-1 day, 23:59:58.500000")]
    [DataRow(0.0000005, "0:00:00")]
    [DataRow(0.0000015, "0:00:00.000002")]
    [DataRow(0.0000025, "0:00:00.000002")]
    [DataRow(0.0000017, "0:00:00.000002")]
    [DataRow(2.0, "0:00:02")]
    public void FromSeconds_Float_RoundsTheMicroseconds(double seconds, string expected)
    {
        Assert.AreEqual(expected, PythonTimeDeltaSeconds.FromSeconds(PyTimeParseSeconds.FromFloat(seconds)).ToString());
    }

    /// <summary><c>PyLong_FromDouble</c> of an infinite whole part raises <c>OverflowError</c>.</summary>
    [TestMethod]
    public void FromSeconds_InfiniteFloat_RaisesOverflowError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(
            () => PythonTimeDeltaSeconds.FromSeconds(PyTimeParseSeconds.FromFloat(double.PositiveInfinity)));

        Assert.AreEqual("OverflowError", error.TypeName);
        Assert.AreEqual("cannot convert float infinity to integer", error.Message);
    }

    /// <summary><c>microseconds_to_delta_ex</c>: days past a C <c>int</c> fail <c>PyLong_AsInt</c>.</summary>
    [TestMethod]
    [DataRow("1000000000000000")]
    [DataRow("-1000000000000000")]
    public void FromSeconds_DaysPastCInt_RaisesOverflowError(string seconds)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(
            () => PythonTimeDeltaSeconds.FromSeconds(PyTimeParseSeconds.FromInteger(BigInteger.Parse(seconds, System.Globalization.CultureInfo.InvariantCulture))));

        Assert.AreEqual("OverflowError", error.TypeName);
        Assert.AreEqual("Python int too large to convert to C int", error.Message);
    }

    /// <summary><c>new_delta_ex</c>'s <c>check_delta_day_range</c>: <c>days=%d; must have magnitude &lt;= 999999999</c>.</summary>
    [TestMethod]
    public void FromSeconds_DaysPastTheRange_RaisesOverflowError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(
            () => PythonTimeDeltaSeconds.FromSeconds(PyTimeParseSeconds.FromInteger(100_000_000_000_000)));

        Assert.AreEqual("days=1157407407; must have magnitude <= 999999999", error.Message);
    }
}
