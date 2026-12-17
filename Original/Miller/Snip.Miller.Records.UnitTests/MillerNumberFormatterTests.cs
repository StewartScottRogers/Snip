namespace Snip.Miller.Records;

/// <summary>
/// Each answer was measured from mlr 6.24.0 with <c>mlr -n put 'end{print ...}'</c>, for example
/// <c>print 1/3; print 2**64; print 6/2; print 7/2</c>.
/// </summary>
[TestClass]
public sealed class MillerNumberFormatterTests
{
    [TestMethod]
    [DataRow(1.0 / 3, "0.3333333333333333")]
    [DataRow(18446744073709551616.0, "18446744073709552000")]
    [DataRow(9223372036854775808.0, "9223372036854776000")]
    [DataRow(3.0, "3")]
    [DataRow(3.5, "3.5")]
    [DataRow(0.30000000000000004, "0.30000000000000004")]
    [DataRow(1e21, "1000000000000000000000")]
    [DataRow(1234567890.0, "1234567890")]
    [DataRow(0.125, "0.125")]
    [DataRow(0.0000001, "0.0000001")]
    [DataRow(0.000015, "0.000015")]
    [DataRow(1.4142135623730951, "1.4142135623730951")]
    [DataRow(1e23, "100000000000000000000000")]
    [DataRow(0.0, "0")]
    [DataRow(-0.0, "-0")]
    [DataRow(-150.0, "-150")]
    [DataRow(-0.5, "-0.5")]
    [DataRow(double.PositiveInfinity, "+Inf")]
    [DataRow(double.NegativeInfinity, "-Inf")]
    [DataRow(double.NaN, "NaN")]
    public void FormatFloat_ComputedFloat_PrintsAsMiller(double value, string expected)
    {
        string text = MillerNumberFormatter.FormatFloat(value);

        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    public void FormatFloat_TinyFloat_PrintsEveryZero()
    {
        string text = MillerNumberFormatter.FormatFloat(1e-300);

        Assert.AreEqual("0." + new string('0', 299) + "1", text);
    }

    [TestMethod]
    [DataRow(3L, "3")]
    [DataRow(-16L, "-16")]
    [DataRow(4611686018427387904L, "4611686018427387904")]
    [DataRow(long.MinValue, "-9223372036854775808")]
    public void FormatInt_ComputedInt_PrintsInDecimal(long value, string expected)
    {
        string text = MillerNumberFormatter.FormatInt(value);

        Assert.AreEqual(expected, text);
    }
}
