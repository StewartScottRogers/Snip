using System.Numerics;
using Snip.Csvkit.Agate.Aggregations;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Aggregations;

/// <summary>
/// Decimal arithmetic in CPython 3.14's default context, pinned from <c>Lib/_pydecimal.py</c> (<c>__add__</c>,
/// <c>_normalize</c>, <c>__pow__</c>, <c>__truediv__</c>, <c>sqrt</c>, <c>normalize</c>, <c>__float__</c>).
/// </summary>
[TestClass]
public sealed class PythonDecimalArithmeticTests
{
    [TestMethod]
    [DataRow("1.5", "2.25", "3.75", DisplayName = "Exact sum at the smaller exponent")]
    [DataRow("1.50", "1", "2.50", DisplayName = "The smaller exponent is kept")]
    [DataRow("0.00", "0", "0.00", DisplayName = "Two zeroes: the smaller exponent")]
    [DataRow("-0", "-0.0", "-0.0", DisplayName = "Two negative zeroes stay negative")]
    [DataRow("-0", "0", "0", DisplayName = "Zeroes of mixed sign are positive under ROUND_HALF_EVEN")]
    [DataRow("0E-50", "1", "1.000000000000000000000000000", DisplayName = "A zero far below: rescaled to exp - prec - 1, then rounded to 28 digits")]
    [DataRow("5", "0E+3", "5", DisplayName = "A zero on the right")]
    [DataRow("1", "-1", "0", DisplayName = "Opposites cancel to zero")]
    [DataRow("1.0", "-1", "0.0", DisplayName = "Opposites cancel at the smaller exponent")]
    [DataRow("-2", "0.5", "-1.5", DisplayName = "Mixed signs")]
    [DataRow("1E+30", "1", "1.000000000000000000000000000E+30", DisplayName = "_normalize replaces an operand wholly below the precision by 1")]
    [DataRow("1", "1E+30", "1.000000000000000000000000000E+30", DisplayName = "_normalize with the larger exponent on the right")]
    [DataRow("NaN", "1", "NaN", DisplayName = "A NaN on the left is the result")]
    [DataRow("1", "-NaN", "-NaN", DisplayName = "A NaN on the right is the result")]
    [DataRow("Infinity", "1", "Infinity", DisplayName = "An infinity on the left")]
    [DataRow("1", "-Infinity", "-Infinity", DisplayName = "An infinity on the right")]
    [DataRow("Infinity", "Infinity", "Infinity", DisplayName = "Infinities of one sign")]
    public void Add_TwoDecimals_ReturnsTheContextSum(string left, string right, string expected)
    {
        PythonDecimal sum = PythonDecimalArithmetic.Add(PythonDecimal.Parse(left), PythonDecimal.Parse(right));

        Assert.AreEqual(expected, sum.ToString());
    }

    [TestMethod]
    [DataRow("Infinity", "-Infinity", DisplayName = "-INF + INF")]
    [DataRow("-Infinity", "Infinity", DisplayName = "INF + -INF")]
    public void Add_OppositeInfinities_RaisesInvalidOperation(string left, string right)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonDecimalArithmetic.Add(PythonDecimal.Parse(left), PythonDecimal.Parse(right)));

        Assert.AreEqual("decimal.InvalidOperation", error.TypeName);
    }

    [TestMethod]
    [DataRow("3", "1.5", "1.5", DisplayName = "Difference")]
    [DataRow("NaN", "1", "NaN", DisplayName = "A NaN on the left")]
    [DataRow("1", "NaN", "NaN", DisplayName = "A NaN on the right is not negated")]
    [DataRow("1", "-Infinity", "Infinity", DisplayName = "Minus a negative infinity")]
    public void Subtract_TwoDecimals_ReturnsTheDifference(string left, string right, string expected)
    {
        PythonDecimal difference = PythonDecimalArithmetic.Subtract(PythonDecimal.Parse(left), PythonDecimal.Parse(right));

        Assert.AreEqual(expected, difference.ToString());
    }

    [TestMethod]
    public void Subtract_EqualInfinities_RaisesInvalidOperation()
    {
        Assert.ThrowsExactly<PythonException>(() => PythonDecimalArithmetic.Subtract(PythonDecimal.Parse("Infinity"), PythonDecimal.Parse("Infinity")));
    }

    [TestMethod]
    [DataRow("1.50", "2.2500", DisplayName = "The square at twice the exponent")]
    [DataRow("-3", "9", DisplayName = "A negative base")]
    [DataRow("0.00", "0", DisplayName = "0 ** 2 is Decimal('0'), exponent 0")]
    [DataRow("Infinity", "Infinity", DisplayName = "An infinity")]
    [DataRow("-Infinity", "Infinity", DisplayName = "A negative infinity squared is positive")]
    [DataRow("NaN", "NaN", DisplayName = "A NaN")]
    [DataRow("1234567890123456", "1.524157875323881726870921384E+30", DisplayName = "31 digits rounded to 28")]
    public void Square_Decimal_ReturnsThePower(string value, string expected)
    {
        Assert.AreEqual(expected, PythonDecimalArithmetic.Square(PythonDecimal.Parse(value)).ToString());
    }

    [TestMethod]
    [DataRow("1", 3, "0.3333333333333333333333333333", DisplayName = "Inexact: 28 digits")]
    [DataRow("2", 3, "0.6666666666666666666666666667", DisplayName = "Inexact, rounded up")]
    [DataRow("10", 4, "2.5", DisplayName = "Exact: trailing zeroes moved toward the ideal exponent")]
    [DataRow("100", 4, "25", DisplayName = "Exact at the ideal exponent")]
    [DataRow("1.00", 4, "0.25", DisplayName = "Exact below the ideal exponent")]
    [DataRow("1", 8, "0.125", DisplayName = "Exact with three places")]
    [DataRow("0.1", 20, "0.005", DisplayName = "Exact, its zeroes stripped up to the ideal exponent")]
    [DataRow("1", 7, "0.1428571428571428571428571429", DisplayName = "An inexact 29th digit of 5 is nudged to 6, so it rounds up")]
    [DataRow("100000000000000000000000000000000000", 3, "3.333333333333333333333333333E+34", DisplayName = "A long dividend: negative shift")]
    [DataRow("0.00", 5, "0.00", DisplayName = "A zero keeps its exponent")]
    [DataRow("NaN", 0, "NaN", DisplayName = "A NaN, even over 0")]
    [DataRow("Infinity", 0, "Infinity", DisplayName = "An infinity, even over 0")]
    [DataRow("-Infinity", 2, "-Infinity", DisplayName = "An infinity keeps its sign")]
    [DataRow("-7", 2, "-3.5", DisplayName = "A negative dividend")]
    public void Divide_DecimalByInteger_ReturnsTheQuotient(string dividend, int divisor, string expected)
    {
        Assert.AreEqual(expected, PythonDecimalArithmetic.Divide(PythonDecimal.Parse(dividend), divisor).ToString());
    }

    [TestMethod]
    [DataRow("0", "decimal.InvalidOperation", DisplayName = "0 / 0 is DivisionUndefined")]
    [DataRow("1", "decimal.DivisionByZero", DisplayName = "x / 0")]
    public void Divide_ByZero_Raises(string dividend, string typeName)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonDecimalArithmetic.Divide(PythonDecimal.Parse(dividend), BigInteger.Zero));

        Assert.AreEqual(typeName, error.TypeName);
    }

    [TestMethod]
    [DataRow("2", "1.414213562373095048801688724", DisplayName = "Inexact")]
    [DataRow("4", "2", DisplayName = "Exact at the ideal exponent")]
    [DataRow("0.25", "0.5", DisplayName = "Exact, half the exponent")]
    [DataRow("1E+1", "3.162277660168379331998893544", DisplayName = "An odd exponent")]
    [DataRow("0.5", "0.7071067811865475244008443621", DisplayName = "An inexact 29th digit of 0 is nudged to 1 before rounding")]
    [DataRow("1000000000000000000000000000000000000000000000000000000000000", "1.000000000000000000000000000E+30", DisplayName = "61 digits, exact: the ideal exponent, then 28 digits")]
    [DataRow("100000000000000000000000000000000000000000000000000000000000", "3.162277660168379331998893544E+29", DisplayName = "60 digits, inexact")]
    [DataRow("1000000000000000000000000000000000000000000000000000000000001", "1.000000000000000000000000000E+30", DisplayName = "61 digits, a nonzero remainder dropped: inexact")]
    [DataRow("0", "0", DisplayName = "Zero")]
    [DataRow("0E-3", "0.00", DisplayName = "A zero at half its exponent, rounded down")]
    [DataRow("-0", "-0", DisplayName = "sqrt(-0) is -0")]
    [DataRow("Infinity", "Infinity", DisplayName = "Positive infinity")]
    [DataRow("NaN", "NaN", DisplayName = "A NaN")]
    public void Sqrt_Decimal_ReturnsTheCorrectlyRoundedRoot(string value, string expected)
    {
        Assert.AreEqual(expected, PythonDecimalArithmetic.Sqrt(PythonDecimal.Parse(value)).ToString());
    }

    [TestMethod]
    [DataRow("-1", DisplayName = "A negative number")]
    [DataRow("-Infinity", DisplayName = "Negative infinity")]
    public void Sqrt_Negative_RaisesInvalidOperation(string value)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonDecimalArithmetic.Sqrt(PythonDecimal.Parse(value)));

        Assert.AreEqual("decimal.InvalidOperation", error.TypeName);
    }

    [TestMethod]
    [DataRow("1.500", "15", -1, DisplayName = "Trailing zeroes into the exponent")]
    [DataRow("1000", "1", 3, DisplayName = "A positive exponent")]
    [DataRow("0.00", "0", 0, DisplayName = "Zero is 0, exponent 0")]
    [DataRow("12", "12", 0, DisplayName = "Nothing to move")]
    public void Normalize_Decimal_ReturnsDigitsAndExponent(string value, string digits, int exponent)
    {
        (string actualDigits, BigInteger actualExponent) = PythonDecimalArithmetic.Normalize(PythonDecimal.Parse(value));

        Assert.AreEqual(digits, actualDigits);
        Assert.AreEqual(new BigInteger(exponent), actualExponent);
    }

    [TestMethod]
    [DataRow("1.5", 1.5, DisplayName = "float(str(self))")]
    [DataRow("-Infinity", double.NegativeInfinity, DisplayName = "An infinity")]
    [DataRow("NaN", double.NaN, DisplayName = "A NaN")]
    public void ToFloat_Decimal_ReturnsTheFloat(string value, double expected)
    {
        Assert.AreEqual(expected, PythonDecimalArithmetic.ToFloat(PythonDecimal.Parse(value)));
    }

    [TestMethod]
    public void FromInteger_Negative_IsExactAtExponentZero()
    {
        Assert.AreEqual("-5", PythonDecimalArithmetic.FromInteger(-5).ToString());
        Assert.AreEqual("0", PythonDecimalArithmetic.Zero.ToString());
    }

    [TestMethod]
    public void IsNaN_SignallingNaN_IsTrue()
    {
        Assert.IsTrue(PythonDecimalArithmetic.IsNaN(PythonDecimal.Parse("sNaN")));
        Assert.IsFalse(PythonDecimalArithmetic.IsNaN(PythonDecimal.Parse("Infinity")));
    }
}
