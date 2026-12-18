namespace Snip.Csvkit.Csvlook.UnitTests;

/// <summary>CPython 3.14's <c>repr(float)</c> (Objects/floatobject.c, <c>float_repr</c> with <c>'r'</c> mode).</summary>
[TestClass]
public sealed class PythonFloatTextTests
{
    [TestMethod]
    [DataRow(double.NaN, "nan", DisplayName = "NaN")]
    [DataRow(double.PositiveInfinity, "inf", DisplayName = "Infinity")]
    [DataRow(double.NegativeInfinity, "-inf", DisplayName = "Negative infinity")]
    [DataRow(0.0, "0.0", DisplayName = "Zero")]
    [DataRow(-0.0, "-0.0", DisplayName = "Negative zero keeps its sign")]
    [DataRow(1.0, "1.0", DisplayName = "A whole number gets .0")]
    [DataRow(1.5, "1.5", DisplayName = "Shortest digits")]
    [DataRow(-250.0, "-250.0", DisplayName = "Zeros pad the integer part")]
    [DataRow(0.001, "0.001", DisplayName = "Positional down to 1e-4")]
    [DataRow(0.0001, "0.0001", DisplayName = "1e-4 is still positional")]
    [DataRow(0.00001, "1e-05", DisplayName = "Below 1e-4, exponent form with two digits")]
    [DataRow(1.5e-7, "1.5e-07", DisplayName = "A fraction in exponent form")]
    [DataRow(1e15, "1000000000000000.0", DisplayName = "Positional below 1e16")]
    [DataRow(1e16, "1e+16", DisplayName = "1e16 is in exponent form")]
    [DataRow(1.25e100, "1.25e+100", DisplayName = "A three-digit exponent")]
    public void Repr_Value_WritesPythonsText(double value, string expected)
    {
        string text = PythonFloatText.Repr(value);

        Assert.AreEqual(expected, text);
    }
}
