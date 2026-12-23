using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Stats1;

[TestClass]
public sealed class Stats1StatisticTests
{
    private static readonly string[] FieldTexts = ["3", "1", "", "4", "1", "1.5", "9", "26", "", "5"];

    /// <summary>
    /// Each expected text was measured from mlr 6.24.0 with <c>stats1 -a {name} -f x</c>, and <c>-i</c>
    /// where it interpolates, over <see cref="FieldTexts"/> as the field <c>x</c>.
    /// </summary>
    [TestMethod]
    [DataRow("count", false, "8")]
    [DataRow("null_count", false, "2")]
    [DataRow("distinct_count", false, "7")]
    [DataRow("mode", false, "1")]
    [DataRow("antimode", false, "3")]
    [DataRow("sum", false, "50.5")]
    [DataRow("mean", false, "6.3125")]
    [DataRow("mad", false, "5.59375")]
    [DataRow("var", false, "70.35267857142857")]
    [DataRow("stddev", false, "8.387650360585411")]
    [DataRow("meaneb", false, "2.9654822240958674")]
    [DataRow("skewness", false, "1.522627206125365")]
    [DataRow("kurtosis", false, "2.0325602077852")]
    [DataRow("min", false, "1")]
    [DataRow("max", false, "26")]
    [DataRow("minlen", false, "1")]
    [DataRow("maxlen", false, "3")]
    [DataRow("p25", false, "1.5")]
    [DataRow("median", false, "4")]
    [DataRow("p2.5000000000000022", false, "1")]
    [DataRow("p1E-05", false, "1")]
    [DataRow("p25", true, "1.375")]
    [DataRow("median", true, "3.5")]
    [DataRow("mean", true, "6.3125")]
    public void Emit_ValuesStats1Takes_MatchesMeasuredStats1(string name, bool interpolate, string expected)
    {
        // stats1 gives empty values to null_count alone.
        IEnumerable<string> texts = FieldTexts.Where(text => text.Length > 0 || name == "null_count");

        string actual = Compute(name, interpolate, texts);

        Assert.AreEqual(expected, actual);
    }

    /// <summary>Each expected text was measured from mlr 6.24.0 with <c>summary --all</c>, which leaves no value out.</summary>
    [TestMethod]
    [DataRow("count", "10")]
    [DataRow("null_count", "2")]
    [DataRow("distinct_count", "8")]
    [DataRow("mode", "1")]
    [DataRow("sum", "50.5")]
    [DataRow("mean", "6.3125")]
    [DataRow("stddev", "8.387650360585411")]
    [DataRow("var", "70.35267857142857")]
    [DataRow("skewness", "1.522627206125365")]
    [DataRow("minlen", "0")]
    [DataRow("maxlen", "3")]
    [DataRow("min", "1")]
    [DataRow("p25", "1.5")]
    [DataRow("median", "5")]
    [DataRow("p75", "26")]
    [DataRow("max", "")]
    public void Emit_EmptyValuesTakenToo_MatchesMeasuredSummary(string name, string expected)
    {
        string actual = Compute(name, interpolate: false, FieldTexts);

        Assert.AreEqual(expected, actual);
    }

    /// <summary>Each expected text was measured from mlr 6.24.0 with <c>stats1 -a {name} -f x</c>. Past twelve values Go's sort does not keep ties in the order they came.</summary>
    [TestMethod]
    [DataRow(13, "1", "1", "1")]
    [DataRow(50, "1", "1", "1.0")]
    [DataRow(100, "1.0", "1.0", "2")]
    [DataRow(120, "1.00", "1", "2")]
    public void Emit_PercentilesOfTiedValues_PicksTheTextMlrPicks(int count, string expectedLow, string expectedMedian, string expectedHigh)
    {
        string[] tied = ["1", "1.0", "1.00", "2"];
        string[] texts = [.. Enumerable.Range(0, count).Select(index => tied[index % tied.Length])];

        (string Low, string Median, string High) actual =
            (Compute("p25", false, texts), Compute("median", false, texts), Compute("p75", false, texts));

        Assert.AreEqual((expectedLow, expectedMedian, expectedHigh), actual);
    }

    [TestMethod]
    public void Emit_ThenMoreValues_CoversAllValuesTaken()
    {
        Assert.IsTrue(Stats1Statistic.TryMake("max", interpolate: false, out Stats1Statistic? statistic));
        statistic.Ingest(MillerValue.FromInt(1));
        string first = statistic.Emit().OutputText;
        statistic.Ingest(MillerValue.FromInt(2));

        string second = statistic.Emit().OutputText;

        Assert.AreEqual("1", first);
        Assert.AreEqual("2", second);
    }

    [TestMethod]
    public void TryMake_TwoPercentiles_ShareNoValues()
    {
        Assert.IsTrue(Stats1Statistic.TryMake("p25", interpolate: false, out Stats1Statistic? first));
        Assert.IsTrue(Stats1Statistic.TryMake("p75", interpolate: false, out Stats1Statistic? second));

        first.Ingest(MillerValue.FromInt(1));
        second.Ingest(MillerValue.FromInt(2));

        Assert.AreEqual("1", first.Emit().OutputText);
        Assert.AreEqual("2", second.Emit().OutputText);
    }

    [TestMethod]
    [DataRow("nosuch")]
    [DataRow("first")]
    [DataRow("p")]
    [DataRow("p100.5")]
    [DataRow("")]
    public void TryMake_UnknownName_GivesNoStatistic(string name)
    {
        bool made = Stats1Statistic.TryMake(name, interpolate: false, out Stats1Statistic? statistic);

        Assert.IsFalse(made);
        Assert.IsNull(statistic);
        Assert.IsFalse(Stats1Statistic.IsKnown(name));
    }

    [TestMethod]
    [DataRow("mean")]
    [DataRow("median")]
    [DataRow("p25")]
    public void IsKnown_KnownName_IsTrue(string name)
    {
        Assert.IsTrue(Stats1Statistic.IsKnown(name));
    }

    private static string Compute(string name, bool interpolate, IEnumerable<string> texts)
    {
        Assert.IsTrue(Stats1Statistic.TryMake(name, interpolate, out Stats1Statistic? statistic));
        foreach (string text in texts)
        {
            statistic.Ingest(MillerValue.InferFromText(text));
        }

        return statistic.Emit().OutputText;
    }
}
