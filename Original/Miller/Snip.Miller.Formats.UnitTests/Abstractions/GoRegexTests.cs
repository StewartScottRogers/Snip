namespace Snip.Miller.Formats.Abstractions;

/// <summary>Messages measured with mlr 6.24.0: <c>mlr --idkvp --ifs-regex PATTERN cat</c>.</summary>
[TestClass]
public sealed class GoRegexTests
{
    [TestMethod]
    [DataRow("(", "mlr: error parsing regexp: missing closing ): `(`")]
    [DataRow("[", "mlr: error parsing regexp: missing closing ]: `[`")]
    [DataRow("a[", "mlr: error parsing regexp: missing closing ]: `[`")]
    [DataRow("a)", "mlr: error parsing regexp: unexpected ): `a)`")]
    [DataRow("*", "mlr: error parsing regexp: missing argument to repetition operator: `*`")]
    public void Compile_BadPattern_ThrowsGoMessage(string pattern, string expected)
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => GoRegex.Compile(pattern));

        Assert.AreEqual(expected, exception.Message);
    }

    [TestMethod]
    public void Compile_OtherBadPattern_ThrowsWithPrefix()
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => GoRegex.Compile(@"\"));

        Assert.StartsWith("mlr: error parsing regexp: ", exception.Message);
    }

    [TestMethod]
    [DataRow("a=1", "x*", -1, "a|=|1")]
    [DataRow("baaa", "a*", -1, "b|")]
    [DataRow("  a  ", "[ \t]+", -1, "|a|")]
    [DataRow("a=1", "x*", 2, "a|=1")]
    [DataRow("abc", "x", -1, "abc")]
    [DataRow("a,b,c", ",", 2, "a|b,c")]
    public void Split_Text_SplitsAsGoDoes(string text, string pattern, int limit, string expected)
    {
        List<string> pieces = GoRegex.Split(GoRegex.Compile(pattern), text, limit);

        Assert.AreEqual(expected, string.Join("|", pieces));
    }
}
