namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary><c>\K</c>, after which the match found is said to start. Every expected match was measured with rg 16.0.0.</summary>
[TestClass]
public sealed class Pcre2MatchStartTests
{
    [TestMethod]
    [DataRow("", "a\\Kb", "aaab ab", "<b><b>")]
    [DataRow("", "\\Ka", "aaab ab", "<a><a><a><a>")]
    [DataRow("", "(?:a\\K)*b", "aaab ab", "<b><b>")]
    [DataRow("", "a\\K", "aaab", "<><>")]
    [DataRow("", "x\\K|a", "xa", "<>")]
    [DataRow("", "(?:\\K)*b", "aaab", "<b>")]
    [DataRow("", "(\\K|a)*b", "aaab", "<b>")]
    [DataRow("", "(?:\\Ka?)*", "aaab", "<><>")]
    [DataRow("", "(?>a\\K)+b", "aaab", "<b>")]
    [DataRow("-r", "(a)\\Ka", "aaab", "<a|a||>")]
    [DataRow("-r", "(?<n>a\\K)b", "ab", "<b|a||a>")]
    [DataRow("-w", "a\\Kb", "ab a b cab", "<b>")]
    [DataRow("-x", "a\\Kb", "ab", "<b>")]
    [DataRow("-i", "A\\KB", "ab", "<b>")]
    public void Find_PatternThatMovesTheStartOfAMatch_FindsWhatRgFinds(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    public void FindGroup_TheGroupThatHoldsTheStart_IsNoGroupOfThePatterns()
    {
        CapturedMatch match = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["(a)\\Kb"], Pcre2 = true }).FindCaptures("ab")[0];

        Assert.AreEqual(new MatchSpan(1, 1), match.FindGroup("0"));
        Assert.AreEqual(new MatchSpan(0, 1), match.FindGroup("1"));
        Assert.IsNull(match.FindGroup("2"));
    }

    [TestMethod]
    [DataRow("(?=\\K)")]
    [DataRow("(?(?=a\\K)a|b)")]
    [DataRow("(?!a\\K)b")]
    public void Build_MatchStartInALookAround_IsRefusedAsByPcre2(string pattern) =>
        StringAssert.Contains(Pcre2Run.Of("", pattern, "a"), "\\K is not allowed in lookarounds");

    [TestMethod]
    [Timeout(60000, CooperativeCancellation = true)]
    public void Find_ManyMatchStartsInALoopOverALongLine_Finishes()
    {
        string pattern = $"(?:{string.Concat(Enumerable.Repeat("\\K", 5000))}a)*b";

        string found = Pcre2Run.Of("", pattern, new string('a', 2000) + "b");

        Assert.AreEqual("<ab>", found);
    }
}
