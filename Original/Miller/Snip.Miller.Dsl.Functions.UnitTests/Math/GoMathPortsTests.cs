namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// The Go math functions snip ports (acosh, cbrt, erf, erfc, expm1, log1p, and the log acosh calls): the rows through <see cref="MathCalls"/> were
/// measured with mlr 6.24.0 to reach each branch; the special cases are Go's documented ones, which mlr's
/// DSL cannot spell.
/// </summary>
[TestClass]
public sealed class GoMathPortsTests
{
    [TestMethod]
    [DataRow("erf", "-0.0", "float -0")]
    [DataRow("expm1", "20", "float 485165194.4097903")]
    [DataRow("expm1", "-3", "float -0.950212931632136")]
    [DataRow("expm1", "-0.5", "float -0.3934693402873666")]
    [DataRow("expm1", "0.4", "float 0.49182469764127035")]
    [DataRow("log1p", "0.5", "float 0.4054651081081644")]
    [DataRow("log1p", "-0.5", "float -0.6931471805599453")]
    [DataRow("log1p", "-0.7", "float -1.203972804325936")]
    [DataRow("log1p", "-0.2928932188134524755992", "float -0.3465735902799727")]
    [DataRow("log1p", "3", "float 1.3862943611198906")]
    [DataRow("cbrt", "27", "float 3")]
    [DataRow("cbrt", "-8", "float -2")]
    [DataRow("cbrt", "2", "float 1.2599210498948732")]
    [DataRow("cbrt", "0.001", "float 0.1")]
    [DataRow("cbrt", "1e-310", "float 0.00000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000004641588833612774")]
    [DataRow("cbrt", "0", "float 0")]
    [DataRow("acosh", "2", "float 1.3169578969248166")]
    [DataRow("acosh", "1", "float 0")]
    [DataRow("acosh", "1.5", "float 0.9624236501192069")]
    [DataRow("acosh", "3", "float 1.7627471740390859")]
    [DataRow("acosh", "1e10", "float 23.7189981105004")]
    [DataRow("acosh", "0.5", "float NaN")]
    public void Call_BranchArguments_GivesMillersAnswer(string name, string arguments, string expected)
    {
        string actual = MathCalls.Evaluate(name, arguments);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void Erf_SpecialCases_GivesGosAnswers()
    {
        Assert.IsTrue(double.IsNaN(GoErrorFunctions.Erf(double.NaN)));
        Assert.AreEqual(1.0, GoErrorFunctions.Erf(double.PositiveInfinity));
        Assert.AreEqual(-1.0, GoErrorFunctions.Erf(double.NegativeInfinity));
    }

    [TestMethod]
    public void Erfc_SpecialCases_GivesGosAnswers()
    {
        Assert.IsTrue(double.IsNaN(GoErrorFunctions.Erfc(double.NaN)));
        Assert.AreEqual(0.0, GoErrorFunctions.Erfc(double.PositiveInfinity));
        Assert.AreEqual(2.0, GoErrorFunctions.Erfc(double.NegativeInfinity));
        Assert.AreEqual(2.0, GoErrorFunctions.Erfc(-30));
    }

    [TestMethod]
    public void Expm1_SpecialCases_GivesGosAnswers()
    {
        Assert.IsTrue(double.IsNaN(GoExpm1.Expm1(double.NaN)));
        Assert.AreEqual(double.PositiveInfinity, GoExpm1.Expm1(double.PositiveInfinity));
        Assert.AreEqual(-1.0, GoExpm1.Expm1(double.NegativeInfinity));
    }

    [TestMethod]
    public void Cbrt_SpecialCases_GivesGosAnswers()
    {
        Assert.IsTrue(double.IsNaN(GoCbrt.Cbrt(double.NaN)));
        Assert.AreEqual(double.PositiveInfinity, GoCbrt.Cbrt(double.PositiveInfinity));
        Assert.AreEqual(double.NegativeInfinity, GoCbrt.Cbrt(double.NegativeInfinity));
    }

    [TestMethod]
    public void Acosh_SpecialCases_GivesGosAnswers()
    {
        Assert.IsTrue(double.IsNaN(GoAcosh.Acosh(double.NaN)));
        Assert.AreEqual(double.PositiveInfinity, GoAcosh.Acosh(double.PositiveInfinity));
    }

    [TestMethod]
    public void Log1p_SpecialCases_GivesGosAnswers()
    {
        Assert.IsTrue(double.IsNaN(GoLog1p.Log1p(double.NaN)));
        Assert.AreEqual(double.PositiveInfinity, GoLog1p.Log1p(double.PositiveInfinity));
        Assert.IsTrue(double.IsNaN(GoLog1p.Log1p(double.NegativeInfinity)));
    }

    [TestMethod]
    public void ToInt64_NaNOrOutOfRange_GivesTheMostNegativeInt()
    {
        Assert.AreEqual(long.MinValue, GoConversions.ToInt64(double.NaN));
        Assert.AreEqual(long.MinValue, GoConversions.ToInt64(1e19));
        Assert.AreEqual(long.MinValue, GoConversions.ToInt64(-1e19));
        Assert.AreEqual(-2L, GoConversions.ToInt64(-2.7));
    }

    [TestMethod]
    public void Invqnorm_EveryProbabilityInRange_Converges()
    {
        for (double probability = 0.001; probability < 1; probability += 0.001)
        {
            double y = NormalDistribution.Invqnorm(probability);

            Assert.IsLessThan(1e-9, Math.Abs(probability - NormalDistribution.Qnorm(y)), probability.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
