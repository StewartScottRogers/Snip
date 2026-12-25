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
    [DataRow("a\\", "mlr: error parsing regexp: trailing backslash at end of expression: ``")]
    [DataRow("(?=a)", "mlr: error parsing regexp: invalid or unsupported Perl syntax: `(?=`")]
    public void Compile_RegexThatDoesNotParse_ThrowsGosMessage(string pattern, string expected)
    {
        MillerRegexParseException exception = Assert.ThrowsExactly<MillerRegexParseException>(() => MillerRegex.Compile(pattern));

        Assert.AreEqual(expected, exception.Message);
        Assert.IsInstanceOfType<Snip.GoRegex.GoRegexSyntaxException>(exception.InnerException);
    }

    /// <summary>Go names what is left of the pattern from the byte on.</summary>
    [TestMethod]
    public void Compile_PatternWithAByteThatIsNotUtf8_ThrowsGosMessage() =>
        Assert.AreEqual(
            "mlr: error parsing regexp: invalid UTF-8: `\udcffb`",
            Assert.ThrowsExactly<MillerRegexParseException>(() => MillerRegex.Compile("a\udcffb")).Message);

    [TestMethod]
    [DataRow("(a*)+", "aa", "aa")]
    [DataRow(@"(\w+)", "aéb", "a")]
    [DataRow("([[:alpha:]]+)", "1ab2", "ab")]
    [DataRow(@"(\p{Greek})", "aα", "α")]
    public void Compile_PatternDotNetReadsOtherwise_CapturesAsGoDoes(string pattern, string text, string expected)
    {
        Assert.AreEqual(expected, MillerRegex.Compile(pattern).Match(text).Groups[1].Value);
    }
}
