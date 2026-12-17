using static Snip.Miller.Dsl.Functions.StatsFunctions.StatsCalls;

namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class PercentileFunctionsTests
{
    private static readonly MillerValue OneToFive = Numbers("1", "2", "3", "4", "5");

    private static MillerValue Interpolate => Map(("il", MillerValue.True));

    [TestMethod]
    public void Median_SortsAndPicksTheUpperMiddle()
    {
        Assert.AreEqual("2", Print("median", Numbers("3", "1", "2")));
        Assert.AreEqual("3", Print("median", Numbers("3", "1", "2", "4")));
        Assert.AreEqual("b", Print("median", Array(Text("c"), Text("a"), Text("b"))));
        Assert.AreEqual("3", Print("median", Map(("a", Number("3")), ("b", Number("1")))));
        Assert.AreSame(MillerValue.Empty, Call("median", Array()));
    }

    [TestMethod]
    public void Median_Options_InterpolateOrTrustTheOrder()
    {
        Assert.AreEqual("2.5", Print("median", Numbers("3", "1", "2", "4"), Map(("interpolate_linearly", MillerValue.True))));
        Assert.AreEqual("2.5", Print("median", Numbers("1", "2", "3", "4"), Interpolate));
        Assert.AreEqual("3", Print("median", Numbers("1", "2", "3", "4"), Map(("il", MillerValue.False))));
        Assert.AreEqual("1", Print("median", Numbers("2", "1", "3"), Map(("ais", MillerValue.True))));
        Assert.AreEqual("8.5", Print("median", Numbers("10", "9", "8", "7"), Map(("ais", MillerValue.True), ("il", MillerValue.True))));
    }

    [TestMethod]
    public void Median_BadOptions_GivesError()
    {
        Assert.AreSame(MillerValue.Error, Call("median", Numbers("1", "2"), Number("3")));
        Assert.AreSame(MillerValue.Error, Call("median", Numbers("1", "2"), Map(("il", Number("3")))));
        Assert.AreSame(MillerValue.Error, Call("median", Numbers("1", "2"), Map(("il", Text("true")))));
        Assert.AreSame(MillerValue.Error, Call("median", Numbers("1", "2"), Map(("il", Number("1")))));
    }

    [TestMethod]
    public void Median_OutputArrayOption_GivesErrorWhereGoPanics() =>
        Assert.AreSame(MillerValue.Error, Call("median", Numbers("2", "1"), Map(("il", MillerValue.True), ("oa", MillerValue.True))));

    [TestMethod]
    [DataRow("25", "2")]
    [DataRow("250", "5")]
    [DataRow("-5", "1")]
    [DataRow("1e300", "1")]
    public void Percentile_NonInterpolated_ClampsGoIntIndex(string percentile, string expected) =>
        Assert.AreEqual(expected, Print("percentile", OneToFive, Number(percentile)));

    [TestMethod]
    public void Percentile_Interpolated_UsesMillersArithmetic()
    {
        Assert.AreEqual("2.5", Print("percentile", OneToFive, Number("37.5"), Interpolate));
        Assert.AreEqual("3", Print("percentile", Numbers("1", "2", "3"), Number("100"), Interpolate));
        Assert.AreEqual("1", Print("percentile", Numbers("1", "2", "3"), Number("-50"), Interpolate));
        Assert.AreEqual("1", Print("percentile", Numbers("0.5", "1.5"), Number("50"), Interpolate));
        Assert.AreEqual("1.5", Print("percentile", Numbers("1", "2"), Number("50"), Interpolate));
        Assert.AreEqual("2", Print("percentile", Numbers("1", "3"), Number("50"), Interpolate));
        Assert.AreSame(MillerValue.Error, Call("percentile", Array(Text("a"), Text("c"), Text("b")), Number("50"), Interpolate));
    }

    [TestMethod]
    [DataRow("250")]
    [DataRow("1e300")]
    public void Percentile_InterpolatedPastTheEnd_GivesErrorWhereGoPanics(string percentile) =>
        Assert.AreSame(MillerValue.Error, Call("percentile", Numbers("1", "2", "3"), Number(percentile), Interpolate));

    [TestMethod]
    public void Percentile_InterpolatedNaN_GivesErrorWhereGoPanics() =>
        Assert.AreSame(MillerValue.Error, Call("percentile", Numbers("1", "2", "3"), MillerValue.FromFloat(double.NaN), Interpolate));

    [TestMethod]
    public void Percentile_NonNumericPercentileOrBadOptions_GivesError()
    {
        Assert.AreSame(MillerValue.Error, Call("percentile", OneToFive, Text("abc")));
        Assert.AreSame(MillerValue.Error, Call("percentile", OneToFive, Text("50")));
        Assert.AreSame(MillerValue.Error, Call("percentile", OneToFive, MillerValue.Empty));
        Assert.AreSame(MillerValue.Error, Call("percentile", Numbers("1", "2", "3"), Number("50"), Numbers("1")));
        Assert.AreSame(MillerValue.Error, Call("percentile", Numbers("1", "2", "3"), Number("50"), Text("x")));
    }

    [TestMethod]
    public void Percentiles_ArrayOfPercentiles_GivesMapKeyedByTheirText()
    {
        Assert.AreEqual("{\n  \"25\": 2,\n  \"75\": 4\n}", Print("percentiles", OneToFive, Numbers("25", "75")));
        Assert.AreEqual("{\n  \"25.0\": 2,\n  \"75.5\": 4,\n  \"p\": (error)\n}", Print("percentiles", OneToFive, Array(Number("25.0"), Number("75.5"), Text("p"))));
        Assert.AreEqual("{\n  \"25\": (error),\n  \"75\": (error)\n}", Print("percentiles", OneToFive, Array(Text("25"), Text("75"))));
        Assert.AreEqual("{\n  \"50\": 3\n}", Print("percentiles", Numbers("1", "2", "3", "4"), Numbers("50", "50")));
        Assert.AreEqual("{\n  \"true\": (error)\n}", Print("percentiles", Numbers("1", "2", "3", "4"), Array(MillerValue.True)));
        Assert.AreEqual("{\n  \"\": (error)\n}", Print("percentiles", Numbers("1", "2", "3"), Array(Text(""))));
        Assert.AreEqual("{\n  \"[50]\": (error),\n  \"{}\": (error)\n}", Print("percentiles", Numbers("1", "2", "3"), Array(Numbers("50"), Map())));
        Assert.AreEqual("{\n  \"1e300\": 1\n}", Print("percentiles", Numbers("1", "2", "3"), Numbers("1e300")));
        Assert.AreEqual("{\n  \"50\": \"\"\n}", Print("percentiles", Array(), Numbers("50")));
    }

    [TestMethod]
    public void Percentiles_Options()
    {
        Assert.AreEqual("[2, 4]", Print("percentiles", OneToFive, Numbers("25", "75"), Map(("oa", MillerValue.True))));
        Assert.AreEqual("{\n  \"50\": 1\n}", Print("percentiles", Numbers("5", "1", "3"), Numbers("50"), Map(("ais", MillerValue.True))));
        Assert.AreEqual("{\n  \"50\": 2\n}", Print("percentiles", Numbers("1", "2", "3"), Numbers("50"), Map(("other", Number("1")))));
        Assert.AreSame(MillerValue.Error, Call("percentiles", Numbers("1", "2", "3"), Numbers("50"), Map(("oa", Text("yes")))));
        Assert.AreSame(MillerValue.Error, Call("percentiles", Map(("a", Number("5"))), Numbers("50"), Map(("ais", MillerValue.True))));
    }

    [TestMethod]
    public void Percentiles_PercentilesNotAnArray_GivesError()
    {
        Assert.AreSame(MillerValue.Error, Call("percentiles", OneToFive, Map(("a", Number("25")))));
        Assert.AreSame(MillerValue.Error, Call("percentiles", OneToFive, Number("25")));
    }
}
