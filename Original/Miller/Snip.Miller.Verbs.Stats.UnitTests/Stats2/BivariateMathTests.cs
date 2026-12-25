namespace Snip.Miller.Verbs.Stats.Stats2;

[TestClass]
public sealed class BivariateMathTests
{
    [TestMethod]
    public void LogisticRegression_NoPoints_StopsAtOnceWithNoSlope()
    {
        (double m, double b) = BivariateMath.LogisticRegression([], []);

        Assert.IsTrue(double.IsNaN(m));
        Assert.IsTrue(double.IsNaN(b));
    }

    [TestMethod]
    public void LogisticRegression_Cancelled_Stops() =>
        Assert.ThrowsExactly<OperationCanceledException>(() => BivariateMath.LogisticRegression([1, 2], [0, 1], new CancellationToken(true)));

    [TestMethod]
    [DataRow(1.5, "1.500000e+00")]
    [DataRow(-0.000123, "-1.230000e-04")]
    [DataRow(1e100, "1.000000e+100")]
    [DataRow(double.NaN, "NaN")]
    [DataRow(double.PositiveInfinity, "+Inf")]
    [DataRow(double.NegativeInfinity, "-Inf")]
    public void GoExponent_Value_IsGoPercentE(double value, string expected)
    {
        string text = BivariateMath.GoExponent(value);

        Assert.AreEqual(expected, text);
    }
}
