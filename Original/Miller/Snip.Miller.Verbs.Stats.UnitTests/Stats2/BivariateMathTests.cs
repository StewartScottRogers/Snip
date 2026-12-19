namespace Snip.Miller.Verbs.Stats.Stats2;

[TestClass]
public sealed class BivariateMathTests
{
    [TestMethod]
    public void RealSymmetricEigensystem_AntisymmetricOffDiagonal_FailsAsMlr()
    {
        double[,] matrix = { { 1.0, 1e-3 }, { -1e-3, 1.0 } };

        VerbRuntimeException exception = Assert.ThrowsExactly<VerbRuntimeException>(() => BivariateMath.RealSymmetricEigensystem(matrix));

        Assert.AreEqual("mlr: Jacobi eigensolver: max iterations (20) exceeded.  Non-symmetric input?\n", exception.StandardErrorText);
        Assert.AreEqual(1, exception.ExitCode);
    }

    [TestMethod]
    public void RealSymmetricEigensystem_Diagonal_KeepsTheLargerFirst()
    {
        double[,] matrix = { { 1.0, 0.0 }, { 0.0, 3.0 } };

        Eigensystem system = BivariateMath.RealSymmetricEigensystem(matrix);

        Assert.AreEqual(new Eigensystem(3.0, 1.0, 0.0, 1.0, 1.0, 0.0), system);
    }

    [TestMethod]
    public void LogisticRegression_NoPoints_StopsAtOnceWithNoSlope()
    {
        (double m, double b) = BivariateMath.LogisticRegression([], []);

        Assert.IsTrue(double.IsNaN(m));
        Assert.IsTrue(double.IsNaN(b));
    }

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
