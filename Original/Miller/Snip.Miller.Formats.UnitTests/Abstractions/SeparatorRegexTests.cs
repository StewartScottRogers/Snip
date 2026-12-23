namespace Snip.Miller.Formats.Abstractions;

/// <summary>Messages measured with mlr 6.24.0: <c>mlr --idkvp --ifs-regex PATTERN cat</c>.</summary>
[TestClass]
public sealed class SeparatorRegexTests
{
    [TestMethod]
    [DataRow("((a)", "missing closing ): `((a)`")]
    [DataRow("a**", "invalid nested repetition operator: `**`")]
    [DataRow(@"\p{Old_Italic}", @"invalid character class range: `\p{Old_Italic}`")]
    public void Compile_PatternGoRefuses_ThrowsMillersMessage(string pattern, string expected)
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => SeparatorRegex.Compile(pattern));

        Assert.AreEqual("mlr: error parsing regexp: " + expected, exception.Message);
    }

    [TestMethod]
    [DataRow("a=1", "x*", -1, "a|=|1")]
    [DataRow("baaa", "a*", -1, "b|")]
    [DataRow("  a  ", "[ \t]+", -1, "|a|")]
    [DataRow("a=1", "x*", 2, "a|=1")]
    [DataRow("abc", "x", -1, "abc")]
    [DataRow("a,b,c", ",", 2, "a|b,c")]
    [DataRow("a1b", @"(\d)", -1, "a|b")]
    [DataRow("a\u0663b", @"\d", -1, "a\u0663b")]
    [DataRow("a\u03B1b", @"\p{Greek}", -1, "a|b")]
    [DataRow("a*b", @"\Q*\E", -1, "a|b")]
    public void Split_Text_SplitsAsGoDoes(string text, string pattern, int limit, string expected)
    {
        List<string> pieces = SeparatorRegex.Split(SeparatorRegex.Compile(pattern), text, limit);

        Assert.AreEqual(expected, string.Join("|", pieces));
    }
}
