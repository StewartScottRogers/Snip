using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Types.Values;

/// <summary>
/// Pins CPython 3.14's <c>Lib/_pydecimal.py</c>: <c>Decimal.__new__</c> over <c>_parser</c> (line 6083),
/// <c>Decimal.__str__</c> (line 982), <c>Decimal.__mul__</c> (line 1218) and <c>_fix</c> (line 1612)
/// in the default context.
/// </summary>
[TestClass]
public sealed class PythonDecimalTests
{
    /// <summary>
    /// <c>__new__</c> keeps the digits and exponent as parsed (line 502: <c>_int = str(int(intpart+fracpart))</c>,
    /// <c>_exp = exp - len(fracpart)</c>) and <c>__str__</c> prints them.
    /// </summary>
    [TestMethod]
    [DataRow("1.50", "1.50")]
    [DataRow("100", "100")]
    [DataRow("007.10", "7.10")]
    [DataRow(".5", "0.5")]
    [DataRow("5.", "5")]
    [DataRow("-0", "-0")]
    [DataRow("+2", "2")]
    [DataRow("0.000001", "0.000001")]
    [DataRow("0.0000001", "1E-7")]
    [DataRow("0E-8", "0E-8")]
    [DataRow("1e5", "1E+5")]
    [DataRow("1E+3", "1E+3")]
    [DataRow("12.3e1", "123")]
    [DataRow("123E-2", "1.23")]
    [DataRow("12.5E+10", "1.25E+11")]
    [DataRow("1_000", "1000")]
    [DataRow(" 3.14 \n", "3.14")]
    [DataRow("\u0661\u0662.\u0663", "12.3")]
    [DataRow("\U0001D7D9\U0001D7DA", "12")]
    [DataRow("Infinity", "Infinity")]
    [DataRow("-inf", "-Infinity")]
    [DataRow("\u0131nf", "Infinity")]
    [DataRow("nan", "NaN")]
    [DataRow("NaN0", "NaN")]
    [DataRow("-NaN007", "-NaN7")]
    [DataRow("sNaN123", "sNaN123")]
    [DataRow("\u017Fnan", "sNaN")]
    public void Parse_Text_KeepsDigitsAndExponentForStr(string text, string expected)
    {
        Assert.AreEqual(expected, PythonDecimal.Parse(text).ToString());
    }

    /// <summary><c>_parser</c> (line 6083) finds no match, so <c>__new__</c> raises <c>ConversionSyntax</c> (line 488).</summary>
    [TestMethod]
    [DataRow("")]
    [DataRow(".")]
    [DataRow("-")]
    [DataRow("E5")]
    [DataRow("1E")]
    [DataRow("1e+")]
    [DataRow("1.2.3")]
    [DataRow("++1")]
    [DataRow("abc")]
    [DataRow("Infin")]
    [DataRow("inf1")]
    [DataRow("NaNx")]
    [DataRow("sna")]
    [DataRow("1 2")]
    public void Parse_NotADecimal_RaisesConversionSyntax(string text)
    {
        Assert.IsNull(PythonDecimal.TryParse(text));
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonDecimal.Parse(text));
        Assert.AreEqual("decimal.InvalidOperation", error.TypeName);
        Assert.AreEqual("[<class 'decimal.ConversionSyntax'>]", error.Message);
    }

    [TestMethod]
    public void Parse_Finite_ExposesSignCoefficientExponentAndKind()
    {
        PythonDecimal value = PythonDecimal.Parse("-12.50");

        Assert.IsTrue(value.IsNegative);
        Assert.AreEqual("1250", value.Coefficient);
        Assert.AreEqual(-2, (int)value.Exponent);
        Assert.AreEqual(PythonDecimalKind.Finite, value.Kind);
        Assert.AreEqual(PythonDecimalKind.Infinity, PythonDecimal.Parse("inf").Kind);
        Assert.AreEqual(PythonDecimalKind.QuietNaN, PythonDecimal.Parse("nan").Kind);
        Assert.AreEqual(PythonDecimalKind.SignalingNaN, PythonDecimal.Parse("snan").Kind);
    }

    /// <summary>
    /// <c>__mul__</c> by <c>Decimal('1')</c> or <c>Decimal('-1')</c> (line 1251: <c>other._int == '1'</c>) keeps
    /// the coefficient and exponent, signs the result, and <c>_fix</c> rounds past 28 digits half to even.
    /// </summary>
    [TestMethod]
    [DataRow("1.50", false, "1.50")]
    [DataRow("1.50", true, "-1.50")]
    [DataRow("-5", true, "5")]
    [DataRow("0", true, "-0")]
    [DataRow("Infinity", true, "-Infinity")]
    [DataRow("-Infinity", true, "Infinity")]
    [DataRow("-NaN5", true, "-NaN5")]
    [DataRow("123456789012345678901234567895", false, "1.234567890123456789012345679E+29")]
    [DataRow("12345678901234567890123456785", false, "1.234567890123456789012345678E+28")]
    [DataRow("12345678901234567890123456775", false, "1.234567890123456789012345678E+28")]
    [DataRow("12345678901234567890123456780", false, "1.234567890123456789012345678E+28")]
    [DataRow("12345678901234567890123456781", false, "1.234567890123456789012345678E+28")]
    [DataRow("99999999999999999999999999999", false, "1.000000000000000000000000000E+29")]
    [DataRow("1E+999999", false, "1E+999999")]
    [DataRow("1E-1000026", false, "1E-1000026")]
    [DataRow("1E-1000027", false, "0E-1000026")]
    [DataRow("5E-1000027", false, "0E-1000026")]
    [DataRow("6E-1000027", false, "1E-1000026")]
    [DataRow("15E-1000027", false, "2E-1000026")]
    [DataRow("1E-1000030", true, "-0E-1000026")]
    [DataRow("0E+1000000", false, "0E+999999")]
    [DataRow("0E-2000000", false, "0E-1000026")]
    [DataRow("NaN123456789012345678901234567890", false, "NaN3456789012345678901234567890")]
    [DataRow("NaN100000000000000000000000000001", false, "NaN1")]
    public void MultiplyBySign_DefaultContext_FixesAsPython(string text, bool negative, string expected)
    {
        Assert.AreEqual(expected, PythonDecimal.Parse(text).MultiplyBySign(negative).ToString());
    }

    /// <summary><c>_fix</c> raises <c>Overflow</c> above <c>Emax</c> (lines 1643 and 1672), which the default context traps.</summary>
    [TestMethod]
    [DataRow("1E+1000000")]
    [DataRow("99999999999999999999999999999E+999971")]
    public void MultiplyBySign_PastEmax_RaisesOverflow(string text)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonDecimal.Parse(text).MultiplyBySign(false));

        Assert.AreEqual("decimal.Overflow", error.TypeName);
        Assert.AreEqual("[<class 'decimal.Overflow'>]", error.Message);
    }

    /// <summary><c>_check_nans</c> (line 696) raises <c>InvalidOperation</c> for a signalling NaN operand.</summary>
    [TestMethod]
    public void MultiplyBySign_SignalingNaN_RaisesInvalidOperation()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonDecimal.Parse("sNaN").MultiplyBySign(true));

        Assert.AreEqual("decimal.InvalidOperation", error.TypeName);
        Assert.AreEqual("[<class 'decimal.InvalidOperation'>]", error.Message);
    }

    [TestMethod]
    public void MultiplyBySign_InRange_ReturnsTheSameValueFromFix()
    {
        PythonDecimal zero = PythonDecimal.Parse("0");

        Assert.AreEqual("0", zero.MultiplyBySign(false).ToString());
        Assert.AreEqual("12", PythonDecimal.Parse("12").MultiplyBySign(false).ToString());
    }

    [TestMethod]
    public void TryParse_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => PythonDecimal.TryParse(null!));
    }
}
