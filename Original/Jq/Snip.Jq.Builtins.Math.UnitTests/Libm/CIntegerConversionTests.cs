using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.UnitTests.Libm;

/// <summary>
/// <see cref="CIntegerConversion"/>: x86-64's truncating conversion, the smallest value for anything that does not fit.
/// </summary>
[TestClass]
public sealed class CIntegerConversionTests
{
    [TestMethod]
    [DataRow(1.9, 1)]
    [DataRow(-2.9, -2)]
    [DataRow(2147483647.0, int.MaxValue)]
    [DataRow(-2147483648.0, int.MinValue)]
    [DataRow(2147483648.0, int.MinValue)]
    [DataRow(-2147483649.0, int.MinValue)]
    [DataRow(double.NaN, int.MinValue)]
    public void ToInt32_Double_TruncatesOrGivesMinimum(double x, int expected)
    {
        int actual = CIntegerConversion.ToInt32(x);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow(1e10, 10000000000L)]
    [DataRow(-2.9, -2L)]
    [DataRow(1e19, long.MinValue)]
    [DataRow(-1e19, long.MinValue)]
    [DataRow(double.NaN, long.MinValue)]
    public void ToInt64_Double_TruncatesOrGivesMinimum(double x, long expected)
    {
        long actual = CIntegerConversion.ToInt64(x);

        Assert.AreEqual(expected, actual);
    }
}
