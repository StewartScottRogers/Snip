namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// The Go math functions snip ports outside <c>GoTrigonometry</c> (acos, acosh, asin, atan, atan2, atanh, cbrt, erf, erfc, expm1, log1p, and the log acosh calls): the rows through <see cref="MathCalls"/> were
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
    [DataRow("asin", "0.5", "float 0.5235987755982989")]
    [DataRow("asin", "-0.5", "float -0.5235987755982989")]
    [DataRow("asin", "0.3", "float 0.3046926540153975")]
    [DataRow("asin", "0.1", "float 0.1001674211615598")]
    [DataRow("asin", "0.7", "float 0.775397496610753")]
    [DataRow("asin", "0.71", "float 0.7894982093461719")]
    [DataRow("asin", "0.8", "float 0.9272952180016123")]
    [DataRow("asin", "0.99", "float 1.4292568534704693")]
    [DataRow("asin", "1", "float 1.5707963267948966")]
    [DataRow("asin", "-1", "float -1.5707963267948966")]
    [DataRow("asin", "1e-10", "float 0.0000000001")]
    [DataRow("asin", "-0.0", "float -0")]
    [DataRow("asin", "-2", "float NaN")]
    [DataRow("acos", "0.5", "float 1.0471975511965976")]
    [DataRow("acos", "-0.5", "float 2.0943951023931957")]
    [DataRow("acos", "0.2", "float 1.3694384060045657")]
    [DataRow("acos", "0.9", "float 0.45102681179626236")]
    [DataRow("acos", "-1", "float 3.141592653589793")]
    [DataRow("acos", "0", "float 1.5707963267948966")]
    [DataRow("acos", "1.5", "float NaN")]
    [DataRow("atan", "0.5", "float 0.4636476090008061")]
    [DataRow("atan", "-0.5", "float -0.4636476090008061")]
    [DataRow("atan", "0.66", "float 0.583373006993856")]
    [DataRow("atan", "0.67", "float 0.590306746935372")]
    [DataRow("atan", "2", "float 1.1071487177940904")]
    [DataRow("atan", "2.5", "float 1.1902899496825317")]
    [DataRow("atan", "10", "float 1.4711276743037345")]
    [DataRow("atan", "-3", "float -1.2490457723982544")]
    [DataRow("atan", "1e300", "float 1.5707963267948966")]
    [DataRow("atan", "-0.0", "float -0")]
    [DataRow("atanh", "0.5", "float 0.5493061443340548")]
    [DataRow("atanh", "-0.5", "float -0.5493061443340548")]
    [DataRow("atanh", "0.1", "float 0.10033534773107558")]
    [DataRow("atanh", "0.3", "float 0.30951960420311175")]
    [DataRow("atanh", "0.9", "float 1.4722194895832204")]
    [DataRow("atanh", "0.99999", "float 6.1030338227611125")]
    [DataRow("atanh", "1e-10", "float 0.0000000001")]
    [DataRow("atanh", "-1", "float -Inf")]
    [DataRow("atanh", "2", "float NaN")]
    [DataRow("atanh", "-0.0", "float -0")]
    [DataRow("atan2", "1.5 -2", "float 2.498091544796509")]
    [DataRow("atan2", "-1.5 -2", "float -2.498091544796509")]
    [DataRow("atan2", "3 0", "float 1.5707963267948966")]
    [DataRow("atan2", "-3 0", "float -1.5707963267948966")]
    [DataRow("atan2", "0 -1", "float 3.141592653589793")]
    [DataRow("atan2", "-0.0 -1", "float -3.141592653589793")]
    [DataRow("atan2", "0 1", "float 0")]
    [DataRow("atan2", "-0.0 1", "float -0")]
    [DataRow("atan2", "0.7 0.3", "float 1.1659045405098132")]
    [DataRow("atan2", "-2 7", "float -0.27829965900511133")]
    [DataRow("atan2", "1e300 1e-300", "float 1.5707963267948966")]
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
    public void Atan_SpecialCases_GivesGosAnswers()
    {
        Assert.IsTrue(double.IsNaN(GoArcTangent.Atan(double.NaN)));
        Assert.AreEqual(Math.PI / 2, GoArcTangent.Atan(double.PositiveInfinity));
        Assert.AreEqual(-Math.PI / 2, GoArcTangent.Atan(double.NegativeInfinity));
    }

    [TestMethod]
    public void Asin_SpecialCases_GivesGosAnswers()
    {
        Assert.IsTrue(double.IsNaN(GoArcTangent.Asin(double.NaN)));
        Assert.IsTrue(double.IsNaN(GoArcTangent.Acos(double.NaN)));
        Assert.IsTrue(double.IsNaN(GoArcTangent.Asin(double.PositiveInfinity)));
    }

    [TestMethod]
    public void Atanh_SpecialCases_GivesGosAnswers()
    {
        Assert.IsTrue(double.IsNaN(GoAtanh.Atanh(double.NaN)));
        Assert.IsTrue(double.IsNaN(GoAtanh.Atanh(-2)));
        Assert.AreEqual(double.PositiveInfinity, GoAtanh.Atanh(1));
    }

    [TestMethod]
    [DataRow(double.NaN, 1.0, double.NaN)]
    [DataRow(1.0, double.NaN, double.NaN)]
    [DataRow(double.PositiveInfinity, double.PositiveInfinity, Math.PI / 4)]
    [DataRow(double.NegativeInfinity, double.PositiveInfinity, -Math.PI / 4)]
    [DataRow(2.0, double.PositiveInfinity, 0.0)]
    [DataRow(-2.0, double.PositiveInfinity, -0.0)]
    [DataRow(double.PositiveInfinity, double.NegativeInfinity, 2.356194490192345)]
    [DataRow(double.NegativeInfinity, double.NegativeInfinity, -2.356194490192345)]
    [DataRow(2.0, double.NegativeInfinity, Math.PI)]
    [DataRow(-2.0, double.NegativeInfinity, -Math.PI)]
    [DataRow(double.PositiveInfinity, 3.0, Math.PI / 2)]
    [DataRow(double.NegativeInfinity, -3.0, -Math.PI / 2)]
    public void Atan2_SpecialCases_GivesGosAnswers(double y, double x, double expected)
    {
        double actual = GoAtan2.Atan2(y, x);

        Assert.AreEqual(BitConverter.DoubleToInt64Bits(expected), BitConverter.DoubleToInt64Bits(actual));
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
