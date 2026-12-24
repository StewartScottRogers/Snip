using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.UnitTests.Libm;

/// <summary>
/// <see cref="FdlibmBessel"/>. Answers measured from the pinned jq-linux-amd64 1.8.2. The rows that need the host's sine,
/// cosine or logarithm run on Windows and Linux, whose C libraries were measured to give the digits these need.
/// </summary>
[TestClass]
public sealed class FdlibmBesselTests
{
    [TestMethod]
    [DataRow(0.00000000000000000001, 1)]
    [DataRow(0.00001, 0.999999999975)]
    [DataRow(0.5, 0.9384698072408129)]
    [DataRow(1, 0.7651976865579666)]
    [DataRow(1.5, 0.5118276717359181)]
    [DataRow(1.99, 0.22966118404558947)]
    [DataRow(-0.5, 0.9384698072408129)]
    [DataRow(-1.5, 0.5118276717359181)]
    [DataRow(double.PositiveInfinity, 0.0)]
    [DataRow(double.NaN, double.NaN)]
    public void J0_BelowTwoOrNotFinite_MatchesJq(double x, double expected) => Assert.AreEqual(expected, FdlibmBessel.J0(x));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow(2, 0.22389077914123567)]
    [DataRow(3, -0.2600519549019335)]
    [DataRow(4, -0.3971498098638474)]
    [DataRow(5, -0.1775967713143383)]
    [DataRow(7, 0.30007927051955563)]
    [DataRow(10, -0.2459357644513483)]
    [DataRow(100, 0.01998585030422312)]
    [DataRow(-3, -0.2600519549019335)]
    [DataRow(1e40, -6.538288347442138e-22)]
    [DataRow(1.7e308, 9.012558816461169e-156)]
    public void J0_TwoOrMore_MatchesJq(double x, double expected) => Assert.AreEqual(expected, FdlibmBessel.J0(x));

    [TestMethod]
    [DataRow(0.00000000000000000001, 5e-21)]
    [DataRow(0.00001, 4.9999999999375e-06)]
    [DataRow(0.5, 0.2422684576748739)]
    [DataRow(1, 0.4400505857449335)]
    [DataRow(1.5, 0.5579365079100996)]
    [DataRow(1.99, 0.5773494940468116)]
    [DataRow(-0.5, -0.2422684576748739)]
    [DataRow(-1.5, -0.5579365079100996)]
    [DataRow(double.PositiveInfinity, 0.0)]
    [DataRow(double.NaN, double.NaN)]
    public void J1_BelowTwoOrNotFinite_MatchesJq(double x, double expected) => Assert.AreEqual(expected, FdlibmBessel.J1(x));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow(2, 0.5767248077568733)]
    [DataRow(3, 0.33905895852593637)]
    [DataRow(4, -0.06604332802354915)]
    [DataRow(5, -0.32757913759146523)]
    [DataRow(7, -0.004682823482345837)]
    [DataRow(10, 0.04347274616886144)]
    [DataRow(100, -0.07714535201411217)]
    [DataRow(-3, -0.33905895852593637)]
    [DataRow(1e40, 7.952011386537067e-21)]
    [DataRow(1.7e308, -6.0527646360794226e-155)]
    public void J1_TwoOrMore_MatchesJq(double x, double expected) => Assert.AreEqual(expected, FdlibmBessel.J1(x));

    [TestMethod]
    [DataRow(0.0, double.NegativeInfinity)]
    [DataRow(-0.5, double.NaN)]
    [DataRow(double.NaN, double.NaN)]
    [DataRow(double.PositiveInfinity, 0.0)]
    public void Y0AndY1_NotAFiniteNumberAboveZero_MatchJq(double x, double expected)
    {
        Assert.AreEqual(expected, FdlibmBessel.Y0(x));
        Assert.AreEqual(expected, FdlibmBessel.Y1(x));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow(0.00000000000000000001, -29.3912282502858)]
    [DataRow(0.00001, -7.403160283701971)]
    [DataRow(0.5, -0.44451873350670656)]
    [DataRow(1, 0.08825696421567698)]
    [DataRow(1.5, 0.38244892379775897)]
    [DataRow(1.99, 0.5092771201920099)]
    [DataRow(2, 0.5103756726497451)]
    [DataRow(3, 0.3768500100127904)]
    [DataRow(4, -0.016940739325064996)]
    [DataRow(5, -0.30851762524903376)]
    [DataRow(7, -0.02594974396720926)]
    [DataRow(10, 0.055671167283599395)]
    [DataRow(100, -0.07724431336508317)]
    [DataRow(1e40, 7.952011386537067e-21)]
    [DataRow(1.7e308, -6.0527646360794226e-155)]
    public void Y0_AboveZero_MatchesJq(double x, double expected) => Assert.AreEqual(expected, FdlibmBessel.Y0(x));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow(0.00000000000000000001, -6.366197723675814e19)]
    [DataRow(0.00001, -63661.97727536548)]
    [DataRow(0.5, -1.4714723926702433)]
    [DataRow(1, -0.7812128213002887)]
    [DataRow(1.5, -0.4123086269739113)]
    [DataRow(1.99, -0.11268140842177402)]
    [DataRow(2, -0.10703243154093756)]
    [DataRow(3, 0.3246744247917999)]
    [DataRow(4, 0.3979257105571)]
    [DataRow(5, 0.1478631433912268)]
    [DataRow(7, -0.30266723702418485)]
    [DataRow(10, 0.2490154242069538)]
    [DataRow(100, -0.020372312002759792)]
    [DataRow(1e40, 6.538288347442138e-22)]
    [DataRow(1.7e308, -9.012558816461169e-156)]
    public void Y1_AboveZero_MatchesJq(double x, double expected) => Assert.AreEqual(expected, FdlibmBessel.Y1(x));
}
