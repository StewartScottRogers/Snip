using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Writing;

/// <summary>Numbers as jq-1.8.2 writes them, measured with <c>jq -n -c '[0.1+0.2, 1e19*10, ...]'</c> and <c>jq -c .</c> on literals.</summary>
[TestClass]
public sealed class JqNumberTextTests
{
    [TestMethod]
    [DataRow(0.30000000000000004, "0.30000000000000004")]
    [DataRow(1e20, "1e+20")]
    [DataRow(3.0, "3")]
    [DataRow(100.0, "100")]
    [DataRow(1e17, "1e+17")]
    [DataRow(1e16, "1e+16")]
    [DataRow(1e15, "1000000000000000")]
    [DataRow(1000000000000000.2, "1000000000000000.2")]
    [DataRow(123456789012345680000.0, "123456789012345680000")]
    [DataRow(12345e15, "12345000000000000000")]
    [DataRow(12345e16, "1.2345e+20")]
    [DataRow(1e-5, "1e-05")]
    [DataRow(1e-6, "1e-06")]
    [DataRow(1e-7, "1e-07")]
    [DataRow(0.0001, "0.0001")]
    [DataRow(0.00015, "0.00015")]
    [DataRow(0.001, "0.001")]
    [DataRow(1.0 / 3, "0.3333333333333333")]
    [DataRow(12345678.9, "12345678.9")]
    [DataRow(-0.5, "-0.5")]
    [DataRow(2e-318, "2e-318")]
    [DataRow(1.7976931348623157e308, "1.7976931348623157e+308")]
    [DataRow(0.0, "0")]
    [DataRow(-0.0, "-0")]
    [DataRow(double.NaN, "null")]
    [DataRow(double.PositiveInfinity, "1.7976931348623157e+308")]
    [DataRow(double.NegativeInfinity, "-1.7976931348623157e+308")]
    public void Format_ComputedNumber_WritesJqsMeasuredText(double value, string expected)
    {
        Assert.AreEqual(expected, JqNumberText.Format(new JqNumber(value)));
    }

    [TestMethod]
    [DataRow("1.000", "1.000")]
    [DataRow("1e1000", "1E+1000")]
    [DataRow("-0", "-0")]
    [DataRow("100000000000000000000000000001", "100000000000000000000000000001")]
    [DataRow("1E2", "1E+2")]
    [DataRow("0.1e-2", "0.001")]
    [DataRow("5e-324", "5E-324")]
    public void Format_NumberReadFromText_KeepsItsCanonicalLiteral(string literal, string expected)
    {
        Assert.IsTrue(JqNumber.TryParseLiteral(System.Text.Encoding.ASCII.GetBytes(literal), out JqNumber? number));

        Assert.AreEqual(expected, JqNumberText.Format(number));
    }
}
