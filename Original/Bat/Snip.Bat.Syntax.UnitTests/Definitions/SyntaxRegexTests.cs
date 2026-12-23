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
    [DataRow(@"(a)\g<2>")]
    [DataRow(@"(a)\g<name>")]
    [DataRow(@"\1x")]
    public void Regex_PatternThatNamesAGroupItLacks_NeverMatches(string pattern)
    {
        Assert.IsFalse(new SyntaxRegex(pattern).Regex.IsMatch("aax\n"));
    }

    [TestMethod]
    public void Regex_LineStart_MatchesAfterEveryLineBreakButNotAtTheEndOfTheText()
    {
        Assert.AreEqual("0 2", string.Join(' ', new SyntaxRegex("^").Regex.Matches("a\nb\n").Select(match => match.Index)));
        Assert.IsTrue(new SyntaxRegex("^").Regex.IsMatch(string.Empty));
        Assert.IsFalse(new SyntaxRegex("^(?!x)").Search("a\n", 1).Success);
    }

    [TestMethod]
    public void Search_PatternThatBacktracksPastItsLimit_FindsNothing()
    {
        SyntaxRegex regex = new("^(a|aa)+$", TimeSpan.FromMilliseconds(50));

        Assert.IsFalse(regex.Search(new string('a', 100) + "b", 0).Success);
        Assert.IsTrue(regex.Search("aaa", 0).Success);
    }
}
