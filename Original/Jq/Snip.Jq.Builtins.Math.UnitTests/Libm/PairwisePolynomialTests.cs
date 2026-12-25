using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.UnitTests.Libm;

/// <summary>
/// <see cref="PairwisePolynomial"/>: every coefficient takes its own power, for an even and an odd number of them.
/// </summary>
[TestClass]
public sealed class PairwisePolynomialTests
{
    [TestMethod]
    [DataRow(new[] { 1.0, 2.0 }, 21.0)]
    [DataRow(new[] { 1.0, 2.0, 3.0 }, 321.0)]
    [DataRow(new[] { 1.0, 2.0, 3.0, 4.0, 5.0, 6.0 }, 654321.0)]
    [DataRow(new[] { 1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0 }, 7654321.0)]
    public void Evaluate_AtTen_ReadsTheCoefficientsAsDigits(double[] coefficients, double expected)
    {
        double actual = PairwisePolynomial.Evaluate(coefficients, 10.0);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void Evaluate_TermsThatRound_AddsThePairsFromTheLowestPowerUp()
    {
        double actual = PairwisePolynomial.Evaluate([1e16, 1.0, 1.0, 1.0], 1.0);

        Assert.AreEqual(1.0000000000000002e16, actual);
    }
}
