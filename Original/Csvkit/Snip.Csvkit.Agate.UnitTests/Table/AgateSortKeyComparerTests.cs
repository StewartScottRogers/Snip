using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Table;

/// <summary>
/// Python's ordering of agate's sort keys: <c>NullOrder</c> (<c>agate/utils.py</c> lines 40-53), and the
/// comparisons of <c>str</c>, <c>bool</c>, <c>Decimal</c>, <c>date</c>, <c>datetime</c> and <c>timedelta</c>.
/// </summary>
[TestClass]
public sealed class AgateSortKeyComparerTests
{
    [TestMethod]
    [DataRow(null, null, 0, DisplayName = "Two nulls are equal")]
    [DataRow(null, "a", 1, DisplayName = "A null is greater than a value")]
    [DataRow("a", null, -1, DisplayName = "A value is less than a null")]
    [DataRow("a", "b", -1, DisplayName = "Strings")]
    [DataRow(false, true, -1, DisplayName = "False before True")]
    [DataRow(true, true, 0, DisplayName = "Equal booleans")]
    public void CompareValues_TwoValues_OrdersAsPythonDoes(object? left, object? right, int expected)
    {
        int comparison = AgateSortKeyComparer.CompareValues(left, right);

        Assert.AreEqual(expected, Math.Sign(comparison));
    }

    [TestMethod]
    [DataRow("1", "2", -1)]
    [DataRow("2", "1", 1)]
    [DataRow("1.0", "1", 0)]
    [DataRow("0", "-0", 0)]
    [DataRow("-1", "1", -1)]
    [DataRow("-1", "-2", 1)]
    [DataRow("-1", "0", -1)]
    [DataRow("0.5", "0", 1)]
    [DataRow("10", "9.99", 1)]
    [DataRow("1.5", "1.25", 1)]
    [DataRow("123", "1.23E+2", 0)]
    [DataRow("Infinity", "1E+999", 1)]
    [DataRow("-Infinity", "-1E+999", -1)]
    [DataRow("Infinity", "Infinity", 0)]
    [DataRow("-Infinity", "Infinity", -1)]
    [DataRow("1E+999", "Infinity", -1)]
    public void CompareValues_Decimals_OrdersByValue(string left, string right, int expected)
    {
        int comparison = AgateSortKeyComparer.CompareValues(PythonDecimal.Parse(left), PythonDecimal.Parse(right));

        Assert.AreEqual(expected, Math.Sign(comparison));
    }

    [TestMethod]
    [DataRow("NaN", "1")]
    [DataRow("1", "NaN")]
    [DataRow("NaN", "NaN")]
    [DataRow("sNaN", "1")]
    public void CompareValues_NaN_RaisesInvalidOperation(string left, string right)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateSortKeyComparer.CompareValues(PythonDecimal.Parse(left), PythonDecimal.Parse(right)));

        Assert.AreEqual("decimal.InvalidOperation", error.TypeName);
        Assert.AreEqual("[<class 'decimal.InvalidOperation'>]", error.Message);
    }

    [TestMethod]
    public void CompareValues_Dates_OrdersByDate()
    {
        int comparison = AgateSortKeyComparer.CompareValues(new PythonDate(new DateOnly(2020, 1, 2)), new PythonDate(new DateOnly(2020, 1, 1)));

        Assert.AreEqual(1, Math.Sign(comparison));
    }

    [TestMethod]
    public void CompareValues_AwareDateTimes_OrdersByInstant()
    {
        PythonDateTime noonInParis = new(new DateTime(2020, 1, 1, 12, 0, 0), TimeSpan.FromHours(1));
        PythonDateTime elevenThirtyUtc = new(new DateTime(2020, 1, 1, 11, 30, 0), TimeSpan.Zero);

        int comparison = AgateSortKeyComparer.CompareValues(noonInParis, elevenThirtyUtc);

        Assert.AreEqual(-1, Math.Sign(comparison));
    }

    [TestMethod]
    public void CompareValues_NaiveDateTimes_OrdersByFields()
    {
        int comparison = AgateSortKeyComparer.CompareValues(new PythonDateTime(new DateTime(2020, 1, 1, 12, 0, 0), null), new PythonDateTime(new DateTime(2020, 1, 1, 12, 0, 0), null));

        Assert.AreEqual(0, comparison);
    }

    [TestMethod]
    public void CompareValues_NaiveAndAwareDateTimes_RaisesTypeError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateSortKeyComparer.CompareValues(
            new PythonDateTime(new DateTime(2020, 1, 1), TimeSpan.Zero), new PythonDateTime(new DateTime(2020, 1, 1), null)));

        Assert.AreEqual("TypeError", error.TypeName);
        Assert.AreEqual("can't compare offset-naive and offset-aware datetimes", error.Message);
    }

    [TestMethod]
    [DataRow(-1L, 86_399L, 0L, 0L, 0L, 0L, -1, DisplayName = "Minus one second before zero")]
    [DataRow(0L, 1L, 0L, 0L, 0L, 1L, 1, DisplayName = "Seconds before microseconds")]
    [DataRow(2L, 0L, 0L, 2L, 0L, 0L, 0, DisplayName = "Equal")]
    public void CompareValues_TimeDeltas_OrdersByLength(long leftDays, long leftSeconds, long leftMicroseconds, long rightDays, long rightSeconds, long rightMicroseconds, int expected)
    {
        int comparison = AgateSortKeyComparer.CompareValues(
            new PythonTimeDelta(leftDays, leftSeconds, leftMicroseconds), new PythonTimeDelta(rightDays, rightSeconds, rightMicroseconds));

        Assert.AreEqual(expected, Math.Sign(comparison));
    }

    [TestMethod]
    public void CompareKeys_FirstElementsEqual_NextElementDecides()
    {
        int comparison = AgateSortKeyComparer.CompareKeys([null, "b"], [null, "a"]);

        Assert.AreEqual(1, Math.Sign(comparison));
    }

    [TestMethod]
    public void CompareKeys_AllEqual_ReturnsZero()
    {
        int comparison = AgateSortKeyComparer.CompareKeys(["a", null], ["a", null]);

        Assert.AreEqual(0, comparison);
    }
}
