namespace Snip.Bat.Syntax.Definitions;

/// <summary>Checks what a compiled syntax pattern matches.</summary>
[TestClass]
public sealed class SyntaxRegexTests
{
    [TestMethod]
    public void Regex_Pattern_MatchesAtLineBreaks()
    {
        Assert.IsTrue(new SyntaxRegex("^b$").Regex.IsMatch("a\nb\n"));
    }

    [TestMethod]
    [DataRow(@"(a)\g<1>")]
    [DataRow(@"\1x")]
    public void Regex_PatternDotNetCannotExpress_NeverMatches(string pattern)
    {
        Assert.IsFalse(new SyntaxRegex(pattern).Regex.IsMatch("aax\n"));
    }
}
