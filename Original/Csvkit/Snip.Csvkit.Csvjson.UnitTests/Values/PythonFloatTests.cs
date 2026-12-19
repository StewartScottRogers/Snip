using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Csvjson.Values;

namespace Snip.Csvkit.Csvjson.UnitTests.Values;

/// <summary>CPython 3.14's <c>float(str)</c> and <c>repr(float)</c> (<c>Objects/floatobject.c</c>, <c>Python/pystrtod.c</c>).</summary>
[TestClass]
public sealed class PythonFloatTests
{
    [TestMethod]
    [DataRow("1_000.5", 1000.5, DisplayName = "Underscores between digits")]
    [DataRow(" .5 ", 0.5, DisplayName = "A leading point and whitespace")]
    [DataRow("+Infinity", double.PositiveInfinity, DisplayName = "Infinity with a sign")]
    [DataRow("-INF", double.NegativeInfinity, DisplayName = "inf in any case")]
    [DataRow("1e3", 1000.0, DisplayName = "An exponent")]
    public void Parse_Text_ReadsAsFloatDoes(string text, double expected)
    {
        Assert.AreEqual(expected, PythonFloat.Parse(text));
    }

    [TestMethod]
    [DataRow("1__0", DisplayName = "Two underscores")]
    [DataRow("", DisplayName = "Empty")]
    public void Parse_NotAFloat_RaisesValueError(string text)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonFloat.Parse(text));

        Assert.AreEqual("ValueError", error.TypeName);
    }

    [TestMethod]
    [DataRow(1.0, "1.0", DisplayName = "An integral value keeps .0")]
    [DataRow(-0.0, "-0.0", DisplayName = "Negative zero")]
    [DataRow(0.0001, "0.0001", DisplayName = "1e-4 is positional")]
    [DataRow(0.00001, "1e-05", DisplayName = "1e-5 is in exponent form")]
    [DataRow(1.5e-7, "1.5e-07", DisplayName = "Exponent form with a fraction")]
    [DataRow(1e16, "1e+16", DisplayName = "1e16 is in exponent form")]
    [DataRow(123456789012345.6, "123456789012345.6", DisplayName = "Below 1e16 is positional")]
    [DataRow(1e22, "1e+22", DisplayName = "A large power of ten")]
    [DataRow(double.NaN, "nan", DisplayName = "NaN")]
    [DataRow(double.NegativeInfinity, "-inf", DisplayName = "-inf")]
    [DataRow(double.PositiveInfinity, "inf", DisplayName = "inf")]
    public void Repr_Value_FormatsAsReprDoes(double value, string expected)
    {
        Assert.AreEqual(expected, PythonFloat.Repr(value));
    }
}
