using Snip.Csvkit.Agate.Aggregations;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Aggregations;

/// <summary>
/// agate 1.14.2's aggregations (<c>agate/aggregations/*.py</c>) over a table whose columns are a number, a text, a
/// boolean, a date, a datetime and a timedelta, applied as <c>Table.aggregate</c> applies them.
/// </summary>
[TestClass]
public sealed class AgateAggregationTests
{
    private const int NumberColumn = 0;
    private const int TextColumn = 1;
    private const int BooleanColumn = 2;
    private const int DateColumn = 3;
    private const int DateTimeColumn = 4;
    private const int TimeDeltaColumn = 5;

    [TestMethod]
    public void HasNulls_ColumnWithAndWithoutNone_TellsThemApart()
    {
        AgateTable table = Table([D("1"), null], [D("2"), "x"]);

        Assert.AreEqual(false, new AgateHasNulls(NumberColumn).Aggregate(table));
        Assert.AreEqual(true, new AgateHasNulls(TextColumn).Aggregate(table));
    }

    [TestMethod]
    public void Count_ColumnWithNone_CountsTheOtherValues()
    {
        Assert.AreEqual(1, new AgateCount(TextColumn).Aggregate(Table([D("1"), null], [D("2"), "x"])));
    }

    [TestMethod]
    public void MinAndMax_EqualValues_KeepTheFirst()
    {
        AgateTable table = Table([D("1.0")], [D("1")], new object?[] { null }, [D("0.5")], [D("1.00")]);

        Assert.AreEqual("0.5", new AgateMin(NumberColumn).Aggregate(table)!.ToString());
        Assert.AreEqual("1.0", new AgateMax(NumberColumn).Aggregate(table)!.ToString());
    }

    [TestMethod]
    public void MinAndMax_DatesDateTimesAndTimeDeltas_ComparePythonsWay()
    {
        AgateTable table = Table(
            [null, null, null, new PythonDate(new DateOnly(2020, 1, 2)), new PythonDateTime(new DateTime(2020, 1, 1, 9, 0, 0), null), new PythonTimeDelta(0, 90, 0)],
            [null, null, null, new PythonDate(new DateOnly(2019, 5, 1)), new PythonDateTime(new DateTime(2020, 1, 1, 8, 0, 0), null), new PythonTimeDelta(1, 0, 0)]);

        Assert.AreEqual("2019-05-01", new AgateMin(DateColumn).Aggregate(table)!.ToString());
        Assert.AreEqual("2020-01-01 09:00:00", new AgateMax(DateTimeColumn).Aggregate(table)!.ToString());
        Assert.AreEqual("1 day, 0:00:00", new AgateMax(TimeDeltaColumn).Aggregate(table)!.ToString());
    }

    [TestMethod]
    public void MinAndMax_NoValue_AreNone()
    {
        AgateTable table = Table(new object?[] { null });

        Assert.IsNull(new AgateMin(NumberColumn).Aggregate(table));
        Assert.IsNull(new AgateMax(NumberColumn).Aggregate(table));
    }

    [TestMethod]
    public void MinAndMax_NaNAmongNumbers_RaiseInvalidOperation()
    {
        AgateTable table = Table([D("NaN")], [D("1")]);

        Assert.ThrowsExactly<PythonException>(() => new AgateMin(NumberColumn).Aggregate(table));
        Assert.ThrowsExactly<PythonException>(() => new AgateMax(NumberColumn).Aggregate(table));
    }

    [TestMethod]
    public void MinAndMax_OneNaN_IsTheNaN()
    {
        Assert.AreEqual("NaN", new AgateMin(NumberColumn).Aggregate(Table([D("NaN")]))!.ToString());
    }

    [TestMethod]
    [DataRow(TextColumn, DisplayName = "Text")]
    [DataRow(BooleanColumn, DisplayName = "Boolean")]
    public void Validate_TextOrBooleanColumn_RefusesNumericAggregations(int column)
    {
        AgateTable table = Table([D("1"), "x", true]);
        AgateAggregation[] aggregations =
        [
            new AgateMin(column), new AgateMax(column), new AgateSum(column), new AgateMean(column), new AgateMedian(column),
            new AgatePercentiles(column), new AgateVariance(column), new AgateStDev(column), new AgateMaxPrecision(column),
        ];

        foreach (AgateAggregation aggregation in aggregations)
        {
            PythonException error = Assert.ThrowsExactly<PythonException>(() => aggregation.Aggregate(table));
            Assert.AreEqual("agate.exceptions.DataTypeError", error.TypeName);
        }
    }

    [TestMethod]
    public void Validate_MaxLengthOfNumbers_RaisesDataTypeError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => new AgateMaxLength(NumberColumn).Aggregate(Table([D("1")])));

        Assert.AreEqual("MaxLength can only be applied to columns containing Text data.", error.Message);
    }

    [TestMethod]
    public void Sum_Numbers_AddsFromTheIntZero()
    {
        AgateTable table = Table([D("1E+2")], new object?[] { null }, [D("0.5")]);

        Assert.AreEqual("100.5", new AgateSum(NumberColumn).Aggregate(table)!.ToString());
        Assert.AreEqual("100", AgateSum.PythonSum([D("1E+2")]).ToString());
    }

    [TestMethod]
    public void Sum_NoNumber_IsTheIntZero()
    {
        Assert.AreEqual(0, new AgateSum(NumberColumn).Aggregate(Table(new object?[] { null })));
    }

    [TestMethod]
    public void SumAndMean_TimeDeltas_AddAndDivide()
    {
        AgateTable table = Table(
            [null, null, null, null, null, new PythonTimeDelta(0, 1, 0)],
            [null, null, null, null, null, new PythonTimeDelta(0, 0, 0)]);

        Assert.AreEqual("0:00:01", new AgateSum(TimeDeltaColumn).Aggregate(table)!.ToString());
        Assert.AreEqual("0:00:00.500000", new AgateMean(TimeDeltaColumn).Aggregate(table)!.ToString());
        Assert.AreEqual("0:00:00", new AgateSum(TimeDeltaColumn).Aggregate(Table(new object?[] { null }))!.ToString());
    }

    [TestMethod]
    public void Mean_Numbers_DividesTheSum()
    {
        Assert.AreEqual("1.333333333333333333333333333", new AgateMean(NumberColumn).Aggregate(Table([D("1")], [D("3")], [D("0")]))!.ToString());
        Assert.IsNull(new AgateMean(NumberColumn).Aggregate(Table(new object?[] { null })));
    }

    [TestMethod]
    public void Percentiles_FourValues_UseTheCdfMethod()
    {
        IReadOnlyList<object?> quantiles = (IReadOnlyList<object?>)new AgatePercentiles(NumberColumn).Aggregate(Table([D("4")], [D("2")], new object?[] { null }, [D("1")], [D("3")]))!;

        Assert.HasCount(101, quantiles);
        Assert.AreEqual("1", quantiles[0]!.ToString());
        Assert.AreEqual("1.5", quantiles[25]!.ToString());
        Assert.AreEqual("2.5", quantiles[50]!.ToString());
        Assert.AreEqual("4", quantiles[99]!.ToString());
        Assert.AreEqual("4", quantiles[100]!.ToString());
    }

    [TestMethod]
    public void Percentiles_NoValue_Are101Nones()
    {
        IReadOnlyList<object?> quantiles = (IReadOnlyList<object?>)new AgatePercentiles(NumberColumn).Aggregate(Table(new object?[] { null }))!;

        Assert.HasCount(101, quantiles);
        Assert.IsTrue(quantiles.All(quantile => quantile is null));
    }

    [TestMethod]
    public void Median_OddAndEvenCounts_TakeTheMiddle()
    {
        Assert.AreEqual("2", new AgateMedian(NumberColumn).Aggregate(Table([D("3")], [D("1")], [D("2")]))!.ToString());
        Assert.IsNull(new AgateMedian(NumberColumn).Aggregate(Table(new object?[] { null })));
    }

    [TestMethod]
    public void VarianceAndStDev_Numbers_AreTheSampleOnes()
    {
        AgateTable table = Table([D("2")], [D("4")], [D("4")], [D("4")], [D("5")], [D("5")], [D("7")], [D("9")]);

        Assert.AreEqual("4.571428571428571428571428571", new AgateVariance(NumberColumn).Aggregate(table)!.ToString());
        Assert.AreEqual("2.138089935299395077476427847", new AgateStDev(NumberColumn).Aggregate(table)!.ToString());
    }

    [TestMethod]
    public void VarianceAndStDev_NoValue_AreNone()
    {
        Assert.IsNull(new AgateVariance(NumberColumn).Aggregate(Table(new object?[] { null })));
        Assert.IsNull(new AgateStDev(NumberColumn).Aggregate(Table(new object?[] { null })));
    }

    [TestMethod]
    public void Variance_OneValue_RaisesInvalidOperation()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => new AgateStDev(NumberColumn).Aggregate(Table([D("5")])));

        Assert.AreEqual("decimal.InvalidOperation", error.TypeName);
    }

    [TestMethod]
    public void MaxLength_Text_CountsCodePoints()
    {
        Assert.AreEqual("2", new AgateMaxLength(TextColumn).Aggregate(Table([null, "a"], [null, "\U0001F600b"], [null, null]))!.ToString());
        Assert.AreEqual("0", new AgateMaxLength(TextColumn).Aggregate(Table(new object?[] { null, null }))!.ToString());
    }

    [TestMethod]
    [DataRow(new[] { "1.5", "2.250", "1000" }, 2, DisplayName = "Normalized places after the point")]
    [DataRow(new[] { "NaN", "-Infinity", "0.00" }, 0, DisplayName = "NaNs and infinities are skipped; zero normalizes to 0")]
    [DataRow(new[] { "12345678901234567890", "0.123456789012345" }, 8, DisplayName = "Whole and decimal places held within 28")]
    public void MaxPrecision_Numbers_CountsTheMostDecimalPlaces(string[] values, int expected)
    {
        AgateTable table = Table([.. values.Select(value => new object?[] { D(value) })]);

        Assert.AreEqual(expected, new AgateMaxPrecision(NumberColumn).Aggregate(table));
    }

    [TestMethod]
    public void WithoutNullsSorted_NumbersAndNull_SortsTheNumbers()
    {
        IReadOnlyList<object> sorted = AgateColumnValues.WithoutNullsSorted(Table([D("3")], new object?[] { null }, [D("-1")]), NumberColumn);

        Assert.AreEqual("-1,3", string.Join(",", sorted));
    }

    private static PythonDecimal D(string value) => PythonDecimal.Parse(value);

    /// <summary>A table of the six column types; each row lists the leading values, the rest None.</summary>
    private static AgateTable Table(params object?[][] rows)
    {
        AgateDataType[] types = [new AgateNumber(), new AgateText(), new AgateBoolean(), new AgateDate(), new AgateDateTime(), new AgateTimeDelta()];
        List<IReadOnlyList<object?>> padded = [.. rows.Select(row => (IReadOnlyList<object?>)[.. row, .. new object?[types.Length - row.Length]])];
        return new AgateTable(["n", "t", "b", "d", "dt", "td"], types, padded);
    }
}
