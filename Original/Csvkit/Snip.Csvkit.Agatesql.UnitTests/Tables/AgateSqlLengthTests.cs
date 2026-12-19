using System.Numerics;

namespace Snip.Csvkit.Agatesql.Tables;

/// <summary>Pins <c>MaxLength * Decimal(col_len_multiplier)</c> in Python's default decimal context (28 digits, half to even).</summary>
[TestClass]
public sealed class AgateSqlLengthTests
{
    /// <summary>A product within 28 digits is exact; zero times a negative is <c>-0</c>.</summary>
    [TestMethod]
    [DataRow(5, 3, "15")]
    [DataRow(0, -2, "-0")]
    [DataRow(4, -2, "-8")]
    public void Multiply_SmallProduct_IsExact(int maxLength, int multiplier, string expected)
    {
        AgateSqlLength length = AgateSqlLength.Multiply(maxLength, multiplier);

        Assert.AreEqual(expected, length.Decimal.ToString());
        Assert.AreEqual(new BigInteger(maxLength) * multiplier, length.Value);
    }

    /// <summary>Past 28 digits the product is rounded half to even and written with an exponent, as <c>str(Decimal)</c> does.</summary>
    [TestMethod]
    [DataRow("10000000000000000000000000000000", "1.000000000000000000000000000E+31", "10000000000000000000000000000000")]
    [DataRow("12345678901234567890123456785", "1.234567890123456789012345678E+28", "12345678901234567890123456780")]
    [DataRow("12345678901234567890123456775", "1.234567890123456789012345678E+28", "12345678901234567890123456780")]
    [DataRow("12345678901234567890123456786", "1.234567890123456789012345679E+28", "12345678901234567890123456790")]
    [DataRow("12345678901234567890123456784", "1.234567890123456789012345678E+28", "12345678901234567890123456780")]
    [DataRow("123456789012345678901234567851", "1.234567890123456789012345679E+29", "123456789012345678901234567900")]
    [DataRow("99999999999999999999999999995", "1.000000000000000000000000000E+29", "100000000000000000000000000000")]
    public void Multiply_LongProduct_RoundsToContext(string multiplier, string expected, string value)
    {
        AgateSqlLength length = AgateSqlLength.Multiply(1, BigInteger.Parse(multiplier, System.Globalization.CultureInfo.InvariantCulture));

        Assert.AreEqual(expected, length.Decimal.ToString());
        Assert.AreEqual(BigInteger.Parse(value, System.Globalization.CultureInfo.InvariantCulture), length.Value);
    }

    /// <summary>A negative long product keeps its sign.</summary>
    [TestMethod]
    public void Multiply_NegativeLongProduct_KeepsSign()
    {
        AgateSqlLength length = AgateSqlLength.Multiply(2, BigInteger.Parse("-10000000000000000000000000000000", System.Globalization.CultureInfo.InvariantCulture));

        Assert.AreEqual("-2.000000000000000000000000000E+31", length.Decimal.ToString());
        Assert.AreEqual(BigInteger.Parse("-20000000000000000000000000000000", System.Globalization.CultureInfo.InvariantCulture), length.Value);
    }

    /// <summary>An integer minimum is its own <c>str()</c>.</summary>
    [TestMethod]
    public void FromInteger_Value_KeepsIt()
    {
        AgateSqlLength length = AgateSqlLength.FromInteger(-3);

        Assert.AreEqual("-3", length.Decimal.ToString());
        Assert.AreEqual(new BigInteger(-3), length.Value);
    }
}
