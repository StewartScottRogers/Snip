using Snip.Csvkit.In2csv.Json;

namespace Snip.Csvkit.In2csv.UnitTests.Json;

/// <summary><c>float.__repr__</c>, pinned from CPython 3.14's <c>Python/pystrtod.c</c> (<c>format_float_short</c>, mode <c>'r'</c>).</summary>
[TestClass]
public sealed class PythonFloatReprTests
{
    [TestMethod]
    [DataRow(1.5, "1.5")]
    [DataRow(2.0, "2.0")]
    [DataRow(0.0, "0.0")]
    [DataRow(-0.0, "-0.0")]
    [DataRow(0.1, "0.1")]
    [DataRow(0.0001, "0.0001", DisplayName = "Fixed down to four places before the first digit")]
    [DataRow(0.00001, "1e-05", DisplayName = "Exponent below that")]
    [DataRow(1e15, "1000000000000000.0", DisplayName = "Fixed up to sixteen digits")]
    [DataRow(1e16, "1e+16", DisplayName = "Exponent above that")]
    [DataRow(1.2345e-7, "1.2345e-07")]
    [DataRow(123456789012345678.0, "1.2345678901234568e+17")]
    [DataRow(1.7976931348623157e308, "1.7976931348623157e+308")]
    [DataRow(-2.5, "-2.5")]
    [DataRow(double.NaN, "nan")]
    [DataRow(double.PositiveInfinity, "inf")]
    [DataRow(double.NegativeInfinity, "-inf")]
    public void Repr_Float_WritesTheShortestRoundTripDigits(double value, string expected)
    {
        Assert.AreEqual(expected, PythonFloatRepr.Repr(value));
    }
}
