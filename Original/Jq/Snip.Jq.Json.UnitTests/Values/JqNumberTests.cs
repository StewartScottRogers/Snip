using System.Text;

namespace Snip.Jq.Json.Values;

/// <summary>Number literals, as measured from jq-1.8.2 (<c>jq -c .</c> prints the literal; <c>.+0</c> the double).</summary>
[TestClass]
public sealed class JqNumberTests
{
    [TestMethod]
    [DataRow("100000000000000000001", "100000000000000000001", 1e20)]
    [DataRow("1.000", "1.000", 1.0)]
    [DataRow("1e1000", "1E+1000", double.PositiveInfinity)]
    [DataRow("0.1", "0.1", 0.1)]
    [DataRow("-0", "-0", -0.0)]
    [DataRow("1.5e3", "1.5E+3", 1500.0)]
    [DataRow("100e-2", "1.00", 1.0)]
    [DataRow("0.0000001", "1E-7", 1e-7)]
    [DataRow("0e5", "0E+5", 0.0)]
    [DataRow("12345e-10", "0.0000012345", 12345e-10)]
    [DataRow("1E-5", "0.00001", 1e-5)]
    [DataRow("1e-1000000000", "1E-1000000000", 0.0)]
    [DataRow("1e-99999999999999999999", "1E-1000000000000000", 0.0)]
    [DataRow("+1", "1", 1.0)]
    [DataRow(".5", "0.5", 0.5)]
    public void TryParseLiteral_Decimal_KeepsTheCanonicalLiteral(string token, string literal, double value)
    {
        bool parsed = JqNumber.TryParseLiteral(Encoding.ASCII.GetBytes(token), out JqNumber? number);

        Assert.IsTrue(parsed);
        Assert.AreEqual(literal, number!.Literal);
        Assert.AreEqual(value, number.Value);
        Assert.AreEqual(JqValueKind.Number, number.Kind);
    }

    [TestMethod]
    [DataRow("NaN", double.NaN)]
    [DataRow("nan", double.NaN)]
    [DataRow("sNaN", double.NaN)]
    [DataRow("-nan", double.NaN)]
    [DataRow("+nan", double.NaN)]
    [DataRow("Infinity", double.PositiveInfinity)]
    [DataRow("inf", double.PositiveInfinity)]
    [DataRow("Inf", double.PositiveInfinity)]
    [DataRow("-Infinity", double.NegativeInfinity)]
    [DataRow("-inf", double.NegativeInfinity)]
    [DataRow("1e1000000000", double.PositiveInfinity)]
    [DataRow("-1e1000000000", double.NegativeInfinity)]
    public void TryParseLiteral_SpecialOrOverflowing_HasNoLiteral(string token, double value)
    {
        bool parsed = JqNumber.TryParseLiteral(Encoding.ASCII.GetBytes(token), out JqNumber? number);

        Assert.IsTrue(parsed);
        Assert.IsNull(number!.Literal);
        Assert.AreEqual(value, number.Value);
    }

    // jq-1.8.2 answers 3 to copysign(-3; x) for each of these read as x, whatever sign the text gives.
    [TestMethod]
    [DataRow("nan")]
    [DataRow("-nan")]
    [DataRow("+nan")]
    [DataRow("-snan")]
    public void TryParseLiteral_NotANumberWithAnySign_HasAClearSignBit(string token)
    {
        bool parsed = JqNumber.TryParseLiteral(Encoding.ASCII.GetBytes(token), out JqNumber? number);

        Assert.IsTrue(parsed);
        Assert.IsTrue(double.IsNaN(number!.Value));
        Assert.IsFalse(double.IsNegative(number.Value));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("-")]
    [DataRow(".")]
    [DataRow("1e")]
    [DataRow("1e+")]
    [DataRow("1ex")]
    [DataRow("1x")]
    [DataRow("1.2.3")]
    [DataRow("nan123")]
    [DataRow("infinityx")]
    public void TryParseLiteral_NotANumber_Fails(string token)
    {
        bool parsed = JqNumber.TryParseLiteral(Encoding.ASCII.GetBytes(token), out JqNumber? number);

        Assert.IsFalse(parsed);
        Assert.IsNull(number);
    }

    [TestMethod]
    public void Constructor_ComputedNumber_HasNoLiteral()
    {
        JqNumber number = new(2.5);

        Assert.AreEqual(2.5, number.Value);
        Assert.IsNull(number.Literal);
    }
}
