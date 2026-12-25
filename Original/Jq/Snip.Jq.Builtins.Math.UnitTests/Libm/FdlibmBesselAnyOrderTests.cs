using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.UnitTests.Libm;

/// <summary>
/// <see cref="FdlibmBesselAnyOrder"/>. Answers measured from the pinned jq-linux-amd64 1.8.2. The rows that need the
/// host's sine, cosine or logarithm run on Windows and Linux, whose C libraries were measured to give the digits these need.
/// </summary>
[TestClass]
public sealed class FdlibmBesselAnyOrderTests
{
    [TestMethod]
    [DataRow(3, 0.0, 0.0)]
    [DataRow(2, double.PositiveInfinity, 0.0)]
    [DataRow(2, double.NaN, double.NaN)]
    [DataRow(2, 0.00000000000000000001, 1.25e-41)]
    [DataRow(3, 0.00000000000000000001, 2.083333333333333e-62)]
    [DataRow(34, 0.00000000000000000001, 0)]
    public void Jn_ZeroTinyOrNotFinite_MatchesJq(int n, double x, double expected) => Assert.AreEqual(expected, FdlibmBesselAnyOrder.Jn(n, x));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow(0, 3.0, -0.2600519549019335)]
    [DataRow(1, 3.0, 0.33905895852593637)]
    [DataRow(2, 3, 0.4860912605858911)]
    [DataRow(3, 7, -0.16755558799533424)]
    [DataRow(5, 10, -0.23406152818679363)]
    [DataRow(-3, 7, 0.16755558799533424)]
    [DataRow(3, -3, -0.30906272225525167)]
    [DataRow(2, 0.5, 0.03060402345868264)]
    [DataRow(5, 2, 0.007039629755871684)]
    [DataRow(50, 2, 3.2240958394363822e-65)]
    [DataRow(150, 0.5, 0)]
    [DataRow(150, 100, 2.72290217188205e-16)]
    [DataRow(2, 1e100, -3.069679402196794e-51)]
    [DataRow(3, 1e100, 7.364716260962594e-51)]
    [DataRow(4, 1e100, 3.069679402196794e-51)]
    [DataRow(5, 1e100, -7.364716260962594e-51)]
    [DataRow(-3, -3, 0.30906272225525167)]
    public void Jn_EveryWayToTheOrder_MatchesJq(int n, double x, double expected) => Assert.AreEqual(expected, FdlibmBesselAnyOrder.Jn(n, x));

    [TestMethod]
    [DataRow(2, 0.0, double.NegativeInfinity)]
    [DataRow(-2, 0.0, double.NegativeInfinity)]
    [DataRow(-3, 0.0, double.PositiveInfinity)]
    [DataRow(3, -1.0, double.NaN)]
    [DataRow(3, double.NaN, double.NaN)]
    [DataRow(-3, double.PositiveInfinity, 0.0)]
    [DataRow(1, double.PositiveInfinity, 0.0)]
    public void Yn_NotAFiniteNumberAboveZero_MatchesJq(int n, double x, double expected) => Assert.AreEqual(expected, FdlibmBesselAnyOrder.Yn(n, x));

    [TestMethod]
    public void Yn_OrderMinusOneOfInfinity_IsMinusZero() => Assert.IsTrue(double.IsNegative(FdlibmBesselAnyOrder.Yn(-1, double.PositiveInfinity)));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow(int.MinValue, 1e100, -7.364716260962594e-51)]
    [DataRow(0, 3, 0.3768500100127904)]
    [DataRow(-1, 3, -0.3246744247917999)]
    [DataRow(2, 2, -0.6174081041906827)]
    [DataRow(3, 7, 0.26808060304231507)]
    [DataRow(-3, 7, -0.26808060304231507)]
    [DataRow(5, 0.5, -7946.301478807475)]
    [DataRow(150, 100, -10456610216864.338)]
    [DataRow(2, 1e100, 7.364716260962594e-51)]
    [DataRow(3, 1e100, 3.069679402196794e-51)]
    [DataRow(4, 1e100, -7.364716260962594e-51)]
    [DataRow(5, 1e100, -3.069679402196794e-51)]
    public void Yn_AboveZero_MatchesJq(int n, double x, double expected) => Assert.AreEqual(expected, FdlibmBesselAnyOrder.Yn(n, x));
}
