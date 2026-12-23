namespace Snip.Miller.Verbs.BootstrapCi;

[TestClass]
public sealed class GoFloatVerbVTests
{
    /// <summary>Measured from the pinned mlr 6.24.0's message about <c>bootstrap-ci -c</c>, but the negative infinity: its command line splits <c>-inf</c>.</summary>
    [TestMethod]
    [DataRow(0.0, "0")]
    [DataRow(-0.0, "-0")]
    [DataRow(95.0, "95")]
    [DataRow(999999.5, "999999.5")]
    [DataRow(1e6, "1e+06")]
    [DataRow(1234567.25, "1.23456725e+06")]
    [DataRow(-1234567.0, "-1.234567e+06")]
    [DataRow(1e15, "1e+15")]
    [DataRow(1.2345678901234569e+23, "1.2345678901234569e+23")]
    [DataRow(-0.000123, "-0.000123")]
    [DataRow(-0.00001, "-1e-05")]
    [DataRow(double.PositiveInfinity, "+Inf")]
    [DataRow(double.NegativeInfinity, "-Inf")]
    public void Format_Float_GivesGosText(double value, string expected) =>
        Assert.AreEqual(expected, GoFloatVerbV.Format(value));
}
