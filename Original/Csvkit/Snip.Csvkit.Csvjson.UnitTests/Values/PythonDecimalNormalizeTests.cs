using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Csvjson.Values;

namespace Snip.Csvkit.Csvjson.UnitTests.Values;

/// <summary><c>str(Decimal.normalize())</c>, from CPython 3.14's <c>Lib/_pydecimal.py</c>.</summary>
[TestClass]
public sealed class PythonDecimalNormalizeTests
{
    [TestMethod]
    [DataRow("100", "1E+2", DisplayName = "Trailing zeros move into the exponent")]
    [DataRow("1.50", "1.5", DisplayName = "A trailing fraction zero goes")]
    [DataRow("-0.00", "-0", DisplayName = "Zero keeps its sign")]
    [DataRow("0", "0", DisplayName = "Zero")]
    [DataRow("12", "12", DisplayName = "Nothing to strip")]
    [DataRow("1E+999999", "1E+999999", DisplayName = "The exponent stops at Emax")]
    [DataRow("10E+999998", "1E+999999", DisplayName = "Stripped up to Emax")]
    [DataRow("100E+999998", "1.0E+1000000", DisplayName = "A zero left once the exponent reaches Emax")]
    [DataRow("-Infinity", "-Infinity", DisplayName = "An infinity")]
    [DataRow("NaN", "NaN", DisplayName = "A NaN")]
    public void Str_Decimal_IsTheNormalizedText(string text, string expected)
    {
        Assert.AreEqual(expected, PythonDecimalNormalize.Str(PythonDecimal.Parse(text)));
    }
}
