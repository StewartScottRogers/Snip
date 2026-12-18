namespace Snip.Csvkit.Csvsort.UnitTests;

/// <summary><c>repr(float)</c>, pinned from CPython 3.14's <c>Python/pystrtod.c</c> (<c>'r'</c> mode: exponent form when the point position is at most -4 or above 16).</summary>
[TestClass]
public sealed class PythonFloatReprTests
{
    [TestMethod]
    [DataRow(1.0, "1.0")]
    [DataRow(-2.5, "-2.5")]
    [DataRow(0.0, "0.0")]
    [DataRow(-0.0, "-0.0")]
    [DataRow(0.1, "0.1")]
    [DataRow(0.0001, "0.0001")]
    [DataRow(0.00001, "1e-05")]
    [DataRow(0.000015, "1.5e-05")]
    [DataRow(1234567890123456.0, "1234567890123456.0")]
    [DataRow(1e16, "1e+16")]
    [DataRow(1.5e300, "1.5e+300")]
    [DataRow(123.456, "123.456")]
    [DataRow(100.0, "100.0")]
    [DataRow(5e-324, "5e-324")]
    [DataRow(double.PositiveInfinity, "inf")]
    [DataRow(double.NegativeInfinity, "-inf")]
    [DataRow(double.NaN, "nan")]
    public void Format_Value_WritesPythonsRepr(double value, string expected)
    {
        string text = PythonFloatRepr.Format(value);

        Assert.AreEqual(expected, text);
    }
}
