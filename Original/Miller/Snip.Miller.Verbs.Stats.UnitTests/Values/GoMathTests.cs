using System.Globalization;

namespace Snip.Miller.Verbs.Stats.Values;

/// <summary>Expected values were measured from mlr 6.24.0's DSL, e.g. <c>mlr -n put 'end{print exp(-740)}'</c>.</summary>
[TestClass]
public sealed class GoMathTests
{
    [TestMethod]
    [DataRow(1.0, "2.718281828459045")]
    [DataRow(-1.5, "0.22313016014842982")]
    [DataRow(-708.5, "2.006132305331306E-308")]
    [DataRow(-740.0, "4.2E-322")]
    [DataRow(-745.1, "5E-324")]
    [DataRow(-800.0, "0")]
    [DataRow(709.7, "∞")]
    [DataRow(710.0, "∞")]
    public void Exp_Power_MatchesMlr(double power, string expected)
    {
        double result = GoMath.Exp(power);

        Assert.AreEqual(expected, result.ToString("R", CultureInfo.InvariantCulture).Replace("Infinity", "∞", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Exp_NaN_IsNaN()
    {
        double result = GoMath.Exp(double.NaN);

        Assert.IsTrue(double.IsNaN(result));
    }

    [TestMethod]
    public void Exp_NegativeInfinity_IsZero()
    {
        double result = GoMath.Exp(double.NegativeInfinity);

        Assert.AreEqual(0.0, result);
    }

    [TestMethod]
    public void Log_Ten_MatchesMlr()
    {
        double result = GoMath.Log(10.0);

        Assert.AreEqual(2.302585092994046, result);
    }

    [TestMethod]
    public void Log_Zero_IsNegativeInfinity()
    {
        double result = GoMath.Log(0.0);

        Assert.AreEqual(double.NegativeInfinity, result);
    }

    [TestMethod]
    public void Log_Negative_IsNaN()
    {
        double result = GoMath.Log(-1.0);

        Assert.IsTrue(double.IsNaN(result));
    }

    [TestMethod]
    [DataRow(4.0, 8.0)]
    [DataRow(0.0, 0.0)]
    public void PowThreeHalves_Base_MatchesMlr(double value, double expected)
    {
        double result = GoMath.PowThreeHalves(value);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void PowThreeHalves_Negative_IsNaN()
    {
        double result = GoMath.PowThreeHalves(-1.0);

        Assert.IsTrue(double.IsNaN(result));
    }
}
