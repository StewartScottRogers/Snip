namespace Snip.Miller.Verbs.Stats.Stats2;

[TestClass]
public sealed class SymmetricMatrixEigensolverTests
{
    private const double RootHalf = 0.70710678118654752;

    [TestMethod]
    [DataRow(1.0, 3.0, 3.0, 1.0, 0.0, 1.0, 1.0, 0.0, DisplayName = "The second entry is larger")]
    [DataRow(3.0, 1.0, 3.0, 1.0, 1.0, 0.0, 0.0, 1.0, DisplayName = "The first entry is larger")]
    [DataRow(1.0, -3.0, -3.0, 1.0, 0.0, 1.0, 1.0, 0.0, DisplayName = "The larger in magnitude is negative")]
    [DataRow(2.0, 2.0, 2.0, 2.0, 0.0, 1.0, 1.0, 0.0, DisplayName = "A repeated eigenvalue puts the second axis first")]
    [DataRow(0.0, 0.0, 0.0, 0.0, 0.0, 1.0, 1.0, 0.0, DisplayName = "The zero matrix puts the second axis first")]
    [DataRow(double.PositiveInfinity, 0.0, double.PositiveInfinity, 0.0, 1.0, 0.0, 0.0, 1.0, DisplayName = "An infinite entry is larger")]
    [DataRow(double.NaN, 0.0, 0.0, double.NaN, 0.0, 1.0, 1.0, 0.0, DisplayName = "NaN in the first entry goes second")]
    [DataRow(0.0, double.NaN, double.NaN, 0.0, 0.0, 1.0, 1.0, 0.0, DisplayName = "NaN in the second entry goes first")]
    public void Solve_Diagonal_GivesTheEntriesAndTheAxes(double a, double d, double value1, double value2, double x1, double y1, double x2, double y2)
    {
        Eigensystem system = SymmetricMatrixEigensolver.Solve(a, 0.0, d);

        Assert.AreEqual(new Eigensystem(value1, value2, x1, y1, x2, y2), system);
    }

    [TestMethod]
    [DataRow(9.99999999e-7)]
    [DataRow(-9.99999999e-7)]
    public void Solve_OffDiagonalBelowAMillionth_AnswersAsForADiagonalMatrix(double b)
    {
        Eigensystem system = SymmetricMatrixEigensolver.Solve(0.0, b, 0.0);

        Assert.AreEqual(new Eigensystem(0.0, 0.0, 0.0, 1.0, 1.0, 0.0), system);
    }

    // Each matrix is built from its eigenvalues and a 3-4-5 or 45-degree rotation, so the answer is known exactly.
    [TestMethod]
    [DataRow(34.0, 12.0, 41.0, 50.0, 25.0, 0.6, 0.8, 0.8, -0.6, DisplayName = "Second entry larger, positive off-diagonal")]
    [DataRow(34.0, -12.0, 41.0, 50.0, 25.0, -0.6, 0.8, 0.8, 0.6, DisplayName = "Second entry larger, negative off-diagonal")]
    [DataRow(41.0, 12.0, 34.0, 50.0, 25.0, 0.8, 0.6, -0.6, 0.8, DisplayName = "First entry larger, positive off-diagonal")]
    [DataRow(41.0, -12.0, 34.0, 50.0, 25.0, 0.8, -0.6, 0.6, 0.8, DisplayName = "First entry larger, negative off-diagonal")]
    [DataRow(-41.0, 12.0, -34.0, -50.0, -25.0, 0.8, -0.6, 0.6, 0.8, DisplayName = "Both eigenvalues negative")]
    [DataRow(3.0, 1.0, 3.0, 4.0, 2.0, RootHalf, RootHalf, -RootHalf, RootHalf, DisplayName = "Equal entries, positive off-diagonal")]
    [DataRow(3.0, -1.0, 3.0, 4.0, 2.0, -RootHalf, RootHalf, RootHalf, RootHalf, DisplayName = "Equal entries, negative off-diagonal")]
    [DataRow(-7.0, 24.0, 7.0, 25.0, -25.0, 0.6, 0.8, 0.8, -0.6, DisplayName = "Eigenvalues of one magnitude and opposite signs")]
    [DataRow(9.0, 12.0, 16.0, 25.0, 0.0, 0.6, 0.8, 0.8, -0.6, DisplayName = "Singular: points on a line")]
    [DataRow(1.0, 1e-6, 1.0, 1.000001, 0.999999, RootHalf, RootHalf, -RootHalf, RootHalf, DisplayName = "Eigenvalues close together, the off-diagonal a millionth")]
    public void Solve_FullMatrix_GivesTheKnownEigensystem(
        double a, double b, double d, double value1, double value2, double x1, double y1, double x2, double y2)
    {
        Eigensystem system = SymmetricMatrixEigensolver.Solve(a, b, d);

        AssertClose(new Eigensystem(value1, value2, x1, y1, x2, y2), system);
    }

    [TestMethod]
    [DataRow(1000)]
    [DataRow(600)]
    [DataRow(-20)]
    public void Solve_ScaledByAPowerOfTwo_ScalesTheEigenvaluesOnly(int exponent)
    {
        Eigensystem unscaled = SymmetricMatrixEigensolver.Solve(34.0, 12.0, 41.0);

        Eigensystem system = SymmetricMatrixEigensolver.Solve(
            Math.ScaleB(34.0, exponent), Math.ScaleB(12.0, exponent), Math.ScaleB(41.0, exponent));

        Eigensystem expected = unscaled with { Value1 = Math.ScaleB(unscaled.Value1, exponent), Value2 = Math.ScaleB(unscaled.Value2, exponent) };
        Assert.AreEqual(expected, system);
    }

    [TestMethod]
    public void Solve_OneEntryFarSmallerThanTheOther_KeepsTheSmallEigenvalue()
    {
        // The eigenvalues multiply to 1e200 * 1e-5 - 1; subtracting from 1e200 would give 0.
        Eigensystem system = SymmetricMatrixEigensolver.Solve(1e200, 1.0, 1e-5);

        AssertClose(new Eigensystem(1e200, 1e-5, 1.0, 1e-200, -1e-200, 1.0), system);
        Assert.AreEqual(1e-5, system.Value2, 1e-20);
    }

    [TestMethod]
    public void Solve_NearlySingular_KeepsTheSmallEigenvalue()
    {
        // (1 + 2^-30)(1 - 2^-30) - 1 = -2^-60, which a d - b * b rounds to 0; the eigenvalues sum to 2.
        double step = Math.ScaleB(1.0, -30);

        Eigensystem system = SymmetricMatrixEigensolver.Solve(1.0 + step, 1.0, 1.0 - step);

        Assert.AreEqual(-Math.ScaleB(1.0, -61), system.Value2);
    }

    [TestMethod]
    [DataRow(1.0, double.NaN, 1.0)]
    [DataRow(1.0, double.PositiveInfinity, 1.0)]
    [DataRow(double.PositiveInfinity, 1.0, 1.0)]
    [DataRow(1.0, 1.0, double.NegativeInfinity)]
    [DataRow(double.NaN, 1.0, 1.0)]
    public void Solve_NotFinite_StopsWithMlrsError(double a, double b, double d)
    {
        VerbRuntimeException exception = Assert.ThrowsExactly<VerbRuntimeException>(() => SymmetricMatrixEigensolver.Solve(a, b, d));

        Assert.AreEqual("mlr: Jacobi eigensolver: max iterations (20) exceeded.  Non-symmetric input?\n", exception.StandardErrorText);
        Assert.AreEqual(1, exception.ExitCode);
    }

    private static void AssertClose(Eigensystem expected, Eigensystem actual)
    {
        double byValue = 4e-16 * Math.Abs(expected.Value1);
        Assert.AreEqual(expected.Value1, actual.Value1, byValue);
        Assert.AreEqual(expected.Value2, actual.Value2, byValue);
        Assert.AreEqual(expected.Vector1X, actual.Vector1X, 4e-16);
        Assert.AreEqual(expected.Vector1Y, actual.Vector1Y, 4e-16);
        Assert.AreEqual(expected.Vector2X, actual.Vector2X, 4e-16);
        Assert.AreEqual(expected.Vector2Y, actual.Vector2Y, 4e-16);
    }
}
