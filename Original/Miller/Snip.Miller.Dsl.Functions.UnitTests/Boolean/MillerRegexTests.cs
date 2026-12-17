namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

[TestClass]
public sealed class MillerRegexTests
{
    [TestMethod]
    [DataRow("a", "a")]
    [DataRow("ab", "ab")]
    [DataRow("\"a.*b\"", "a.*b")]
    [DataRow("/a.*b/", "a.*b")]
    [DataRow("\"a.*b\"i", "(?i)a.*b")]
    [DataRow("/a.*b/i", "(?i)a.*b")]
    [DataRow("\"a", "\"a")]
    [DataRow("/ai", "/ai")]
    public void ToPattern_MillerSyntax_GivesGoPattern(string millerRegex, string expected)
    {
        Assert.AreEqual(expected, MillerRegex.ToPattern(millerRegex));
    }

    [TestMethod]
    public void Compile_SameRegexTwice_GivesTheCachedRegex()
    {
        Assert.AreSame(MillerRegex.Compile("\"cache-me\""), MillerRegex.Compile("cache-me"));
    }

    [TestMethod]
    [DataRow("a[b", "mlr: error parsing regexp: missing closing ]: `[b`")]
    [DataRow("(a", "mlr: error parsing regexp: missing closing ): `(a`")]
    [DataRow("a)", "mlr: error parsing regexp: unexpected ): `a)`")]
    [DataRow("*a", "mlr: error parsing regexp: missing argument to repetition operator: `*`")]
    public void Compile_RegexThatDoesNotParse_ThrowsGosMessage(string pattern, string expected)
    {
        MillerRegexParseException exception = Assert.ThrowsExactly<MillerRegexParseException>(() => MillerRegex.Compile(pattern));

        Assert.AreEqual(expected, exception.Message);
        Assert.IsInstanceOfType<System.Text.RegularExpressions.RegexParseException>(exception.InnerException);
    }

    [TestMethod]
    public void Compile_OtherParseError_KeepsTheDotNetMessage()
    {
        MillerRegexParseException exception = Assert.ThrowsExactly<MillerRegexParseException>(() => MillerRegex.Compile("a\\"));

        Assert.StartsWith("mlr: error parsing regexp: ", exception.Message);
    }
}
