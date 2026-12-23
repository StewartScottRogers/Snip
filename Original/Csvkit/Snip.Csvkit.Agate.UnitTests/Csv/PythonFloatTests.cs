using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.UnitTests.Csv;

/// <summary>Pins CPython's <c>float(str)</c> and <c>repr(float)</c> (<c>Objects/floatobject.c</c>, <c>Python/pystrtod.c</c>).</summary>
[TestClass]
public sealed class PythonFloatTests
{
    [TestMethod]
    [DataRow(" 1_000.5 ", 1000.5)]
    [DataRow(".5", 0.5)]
    [DataRow("5.", 5.0)]
    [DataRow("-1e5", -100000.0)]
    [DataRow("+2E-2", 0.02)]
    [DataRow("inf", double.PositiveInfinity)]
    [DataRow("-Infinity", double.NegativeInfinity)]
    public void Parse_FloatText_ReadsTheValue(string text, double expected)
    {
        Assert.AreEqual(expected, PythonFloat.Parse(text));
    }

    [TestMethod]
    public void Parse_NanInAnyCase_ReadsNaN()
    {
        Assert.IsTrue(double.IsNaN(PythonFloat.Parse("NaN")));
        Assert.IsTrue(double.IsNaN(PythonFloat.Parse("+nan")));
    }

    [TestMethod]
    [DataRow("abc", "could not convert string to float: 'abc'")]
    [DataRow("1__0", "could not convert string to float: '1__0'")]
    [DataRow("", "could not convert string to float: ''")]
    public void Parse_NotAFloat_RaisesValueError(string text, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonFloat.Parse(text));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    [DataRow(0.0, "0.0")]
    [DataRow(-0.0, "-0.0")]
    [DataRow(1.5, "1.5")]
    [DataRow(12.0, "12.0")]
    [DataRow(100.0, "100.0")]
    [DataRow(1234.5, "1234.5")]
    [DataRow(-123.456, "-123.456")]
    [DataRow(0.0001, "0.0001")]
    [DataRow(0.00012, "0.00012")]
    [DataRow(1.5e-5, "1.5e-05")]
    [DataRow(1e-100, "1e-100")]
    [DataRow(1e16, "1e+16")]
    [DataRow(1.2345e20, "1.2345e+20")]
    [DataRow(9999999999999998.0, "9999999999999998.0")]
    [DataRow(1e15, "1000000000000000.0")]
    [DataRow(123456789012345.6, "123456789012345.6")]
    [DataRow(123456789012345678.0, "1.2345678901234568e+17")]
    [DataRow(1.7976931348623157e308, "1.7976931348623157e+308")]
    [DataRow(double.Epsilon, "5e-324")]
    [DataRow(1e-5, "1e-05")]
    [DataRow(double.PositiveInfinity, "inf")]
    [DataRow(double.NegativeInfinity, "-inf")]
    [DataRow(double.NaN, "nan")]
    public void Repr_Value_FormatsAsPython(double value, string expected)
    {
        Assert.AreEqual(expected, PythonFloat.Repr(value));
    }
}
