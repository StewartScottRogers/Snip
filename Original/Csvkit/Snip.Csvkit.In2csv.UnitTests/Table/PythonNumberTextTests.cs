using System.Numerics;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.UnitTests.Table;

/// <summary>CPython 3.14's <c>int(str)</c> and <c>float(str)</c> grammar (<c>Objects/longobject.c</c>, <c>Python/pystrtod.c</c>).</summary>
[TestClass]
public sealed class PythonNumberTextTests
{
    [TestMethod]
    [DataRow(" -5 ", "-5", DisplayName = "Whitespace and a sign")]
    [DataRow("1_000", "1000", DisplayName = "Underscores between digits")]
    [DataRow("+7", "7", DisplayName = "A plus sign")]
    public void ParseInteger_PythonInteger_ReturnsItsValue(string text, string expected)
    {
        Assert.AreEqual(BigInteger.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), PythonNumberText.ParseInteger(text));
    }

    [TestMethod]
    [DataRow("1__0", DisplayName = "Two underscores")]
    [DataRow("1.0", DisplayName = "A fraction")]
    [DataRow("", DisplayName = "Empty")]
    public void ParseInteger_NotAnInteger_ReturnsNull(string text)
    {
        Assert.IsNull(PythonNumberText.ParseInteger(text));
    }

    [TestMethod]
    [DataRow("1.5", 1.5, DisplayName = "A fraction")]
    [DataRow(" .5 ", 0.5, DisplayName = "No integer part")]
    [DataRow("5.", 5.0, DisplayName = "No fraction digits")]
    [DataRow("1_0.2_5e1", 102.5, DisplayName = "Underscores and an exponent")]
    [DataRow("-Infinity", double.NegativeInfinity, DisplayName = "-Infinity")]
    [DataRow("+INF", double.PositiveInfinity, DisplayName = "INF in upper case")]
    public void ParseFloat_PythonFloat_ReturnsItsValue(string text, double expected)
    {
        Assert.AreEqual(expected, PythonNumberText.ParseFloat(text));
    }

    [TestMethod]
    public void ParseFloat_Nan_ReturnsNaN()
    {
        Assert.IsTrue(double.IsNaN(PythonNumberText.ParseFloat("-nan")!.Value));
    }

    [TestMethod]
    [DataRow("1.2.3", DisplayName = "Two points")]
    [DataRow("e5", DisplayName = "No mantissa")]
    [DataRow("1_", DisplayName = "A trailing underscore")]
    public void ParseFloat_NotAFloat_ReturnsNull(string text)
    {
        Assert.IsNull(PythonNumberText.ParseFloat(text));
    }
}
