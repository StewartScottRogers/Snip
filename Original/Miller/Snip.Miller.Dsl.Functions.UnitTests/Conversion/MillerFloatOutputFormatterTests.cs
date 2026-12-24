namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>Expected texts measured with <c>mlr --ofmt</c> on the pinned mlr 6.24.0, with DKVP output.</summary>
[TestClass]
public sealed class MillerFloatOutputFormatterTests
{
    [TestMethod]
    [DataRow("%.3f", 0.1234567, "0.123")]
    [DataRow("%.3lf", 0.1234567, "0.123")]
    [DataRow("%.3e", 0.1234567, "1.235e-01")]
    [DataRow("%.3fX", 0.1234567, "0.123X")]
    [DataRow("%08.3lf", 0.1234567, "0000.123")]
    [DataRow("%d", 0.1234567, "0")]
    [DataRow("%5d", 0.1234567, "    0")]
    [DataRow("%x", 17.5, "11")]
    [DataRow("%_d", 1234567.891, "1,234,567")]
    [DataRow("%_f", 1234567.891, "1,234,567.891000")]
    [DataRow("%s", 0.1234567, "0.1234567", DisplayName = "text format")]
    [DataRow("[%s]", 1234567.891, "1.234567891e+06", DisplayName = "text format, large float")]
    [DataRow("%'.3f", 0.1234567, "0.1234567", DisplayName = "no number's verb")]
    [DataRow("%.2000000000f", 0.1234567, "%!(NOVERB)%!(EXTRA float64=0.1234567)", DisplayName = "precision Go does not read")]
    [DataRow("%999999999d", 0.1234567, "%!(NOVERB)%!(EXTRA int=0)", DisplayName = "width Go does not read")]
    public void TryCreate_UsableFormat_FormatsAsMlr(string format, double value, string expected)
    {
        Func<double, string>? formatFloat = MillerFloatOutputFormatter.TryCreate(format, out string? error);

        Assert.IsNull(error);
        Assert.AreEqual(expected, formatFloat!(value));
    }

    [TestMethod]
    [DataRow("abc", "mlr: unhandled format string \"abc\": no leading \"%\"")]
    [DataRow("%.3f %.3f", "mlr: unhandled format string \"%.3f %.3f\": needs no \"%\" after the first")]
    [DataRow("%.1101f", "mlr: snip formats no float with a format, width or precision of more than 1100 characters.")]
    [DataRow("%-1101d", "mlr: snip formats no float with a format, width or precision of more than 1100 characters.")]
    public void TryCreate_UnusableFormat_SaysWhy(string format, string expected)
    {
        Assert.IsNull(MillerFloatOutputFormatter.TryCreate(format, out string? error));

        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    public void TryCreate_LongFormat_IsUsableUpToTheLimitOrWhereNothingOfItIsWritten()
    {
        string longest = "%f" + new string('x', MillerFloatOutputFormatter.LongestFormat - 2);

        Assert.HasCount(longest.Length - 2 + "0.500000".Length, MillerFloatOutputFormatter.TryCreate(longest, out _)!(0.5));
        Assert.IsNull(MillerFloatOutputFormatter.TryCreate(longest + "x", out _));
        Assert.HasCount(1102, MillerFloatOutputFormatter.TryCreate("%.1100f", out _)!(0.5));
        Assert.AreEqual("0.5", MillerFloatOutputFormatter.TryCreate("%s" + longest[2..] + "x", out _)!(0.5));
    }
}
