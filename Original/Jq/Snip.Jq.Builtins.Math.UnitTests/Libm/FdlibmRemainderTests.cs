using System.Globalization;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.UnitTests.Libm;

/// <summary>
/// <see cref="FdlibmRemainder"/>. Answers measured from the pinned jq-1.8.2 binaries' <c>remainder</c>, the same on
/// jq-windows-amd64 and jq-linux-amd64.
/// </summary>
[TestClass]
public sealed class FdlibmRemainderTests
{
    [TestMethod]
    [DataRow("5", "3", "-1")]
    [DataRow("-7", "2", "1")]
    [DataRow("3", "2", "-1")]
    [DataRow("5", "1.7976931348623157e308", "5")]
    [DataRow("-1e308", "1.5e308", "5E+307")]
    [DataRow("3e-308", "2e-308", "-9.999999999999994E-309")]
    [DataRow("2.5e-308", "2e-308", "5E-309")]
    [DataRow("1e-308", "4e-308", "1E-308")]
    [DataRow("5e-324", "1e-323", "5E-324")]
    [DataRow("1.5e-323", "1e-323", "-5E-324")]
    [DataRow("1", "NaN", "NaN")]
    [DataRow("-3", "3", "-0")]
    public void Remainder_Arguments_MatchesJq(string x, string y, string expected)
    {
        double actual = FdlibmRemainder.Remainder(Parse(x), Parse(y));

        Assert.AreEqual(expected, actual.ToString("R", CultureInfo.InvariantCulture));
    }

    private static double Parse(string text) => double.Parse(text, CultureInfo.InvariantCulture);
}
