using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Csv;

/// <summary>Pins CPython's <c>str()</c> of a written field, <c>PyNumber_Check</c> and <c>repr(str)</c>.</summary>
[TestClass]
public sealed class PythonTextTests
{
    [TestMethod]
    public void Str_Values_WritesPythonText()
    {
        Assert.AreEqual("True", PythonText.Str(true));
        Assert.AreEqual("False", PythonText.Str(false));
        Assert.AreEqual("0.5", PythonText.Str(0.5f));
        Assert.AreEqual("2.0", PythonText.Str(2.0));
        Assert.AreEqual("1.50", PythonText.Str(1.50m));
        Assert.AreEqual("-7", PythonText.Str(-7L));
        Assert.AreEqual("12345678901234567890", PythonText.Str(BigInteger.Parse("12345678901234567890", System.Globalization.CultureInfo.InvariantCulture)));
        Assert.AreEqual("text", PythonText.Str(new Named("text")));
        Assert.AreEqual(string.Empty, PythonText.Str(new Named(null)));
    }

    [TestMethod]
    public void IsNumber_Values_IsTrueOnlyForNumbers()
    {
        Assert.IsTrue(PythonText.IsNumber(true));
        Assert.IsTrue(PythonText.IsNumber(1));
        Assert.IsTrue(PythonText.IsNumber(1.5));
        Assert.IsTrue(PythonText.IsNumber(PythonDecimal.Parse("1.50")));
        Assert.IsFalse(PythonText.IsNumber("1"));
        Assert.IsFalse(PythonText.IsNumber(null));
    }

    [TestMethod]
    [DataRow("abc", "'abc'")]
    [DataRow("it's", "\"it's\"")]
    [DataRow("a'b\"c", "'a\\'b\"c'")]
    [DataRow("\t\n\r\\\u0001\u007f", "'\\t\\n\\r\\\\\\x01\\x7f'")]
    public void Repr_Text_QuotesAndEscapesAsPython(string text, string expected)
    {
        Assert.AreEqual(expected, PythonText.Repr(text));
    }

    private sealed class Named(string? name)
    {
        public override string? ToString() => name;
    }
}
