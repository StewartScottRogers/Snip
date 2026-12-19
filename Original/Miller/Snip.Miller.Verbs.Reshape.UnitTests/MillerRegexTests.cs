namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class MillerRegexTests
{
    [TestMethod]
    [DataRow("x", "x")]
    [DataRow("\"x\"", "x")]
    [DataRow("/x/", "x")]
    [DataRow("\"x\"i", "(?i)x")]
    [DataRow("/x/i", "(?i)x")]
    [DataRow("\"\"", "")]
    [DataRow("\"i", "\"i")]
    [DataRow("/i", "/i")]
    [DataRow("\"x", "\"x")]
    [DataRow("/x", "/x")]
    [DataRow("", "")]
    public void Unwrap_Pattern_DropsMillersDelimiters(string pattern, string expected)
    {
        string unwrapped = MillerRegex.Unwrap(pattern);

        Assert.AreEqual(expected, unwrapped);
    }

    [TestMethod]
    public void Compile_CaseInsensitive_MatchesEitherCase()
    {
        System.Text.RegularExpressions.Regex regex = MillerRegex.Compile("reshape", "\"X\"i");

        Assert.IsTrue(regex.IsMatch("x"));
    }

    [TestMethod]
    public void Compile_BadPattern_ThrowsMillersMessage()
    {
        VerbConstructionException exception = Assert.ThrowsExactly<VerbConstructionException>(() => MillerRegex.Compile("nest", "("));

        Assert.AreEqual("mlr nest: cannot compile regex [(]", exception.Message);
    }
}
