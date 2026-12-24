using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>How a matcher searches from a position, and what bounds the time one search takes (ADR-0301).</summary>
[TestClass]
public sealed class CompiledPatternTests
{
    private const string DotNetFailed = "snip search cannot match this pattern: .NET's regular expressions failed on the text";

    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(50);

    // Forty letters a: a backtracking engine tries about 2^40 ways to match (a+)+ before anything but another a.
    private static readonly string Hostile = new string('a', 40) + "b";

    [TestMethod]
    [DataRow("c?b", "eabbanc", "2:b,3:b")]
    [DataRow("a?c+", "oneocnoe cc", "4:c,9:cc")]
    [DataRow("b?\\s^", "x\nbar\nx", "1:\n,5:\n")]
    public void FindMatches_PatternThatStartsWithAnOptionalPart_FindsEveryMatch(string pattern, string text, string expected)
    {
        RipgrepMatcher matcher = Build(new MatcherOptions { Patterns = [pattern], Multiline = true });

        Assert.AreEqual(expected, string.Join(",", matcher.FindMatches(text).Select(match => $"{match.Index}:{text.Substring(match.Index, match.Length)}")));
    }

    [TestMethod]
    public void FindMatches_PatternThatBacktracksWithoutEnd_IsFinishedInLinearTime()
    {
        RipgrepMatcher matcher = Build(new MatcherOptions { Patterns = ["(a+)+c|b"], LinearFallbackLimit = Short });

        Assert.AreEqual(new MatchSpan(40, 1), matcher.FindMatches(Hostile).Single());
        Assert.AreEqual(new MatchSpan(40, 1), matcher.FindFirstInRest(Hostile, 0));
        Assert.IsTrue(matcher.SelectsLine(Hostile));
    }

    [TestMethod]
    [DataRow(true, "(a+)+$", "PCRE2: error matching: match limit exceeded")]
    [DataRow(false, "(a+)+$", "the pattern needs backtracking, and one search with it took longer than 0.05 seconds")]
    public void Search_PatternOnlyBacktrackingCanRun_IsGivenUpAfterTheLimit(bool pcre2, string pattern, string message)
    {
        // -w needs a look-around, which only the backtracking engine has.
        RipgrepMatcher matcher = Build(new MatcherOptions { Patterns = [pattern], Pcre2 = pcre2, WordRegexp = !pcre2, BacktrackingLimit = Short });

        Assert.AreEqual(message, Assert.ThrowsExactly<PatternSearchException>(() => matcher.SelectsLine(Hostile)).Message);
        Assert.AreEqual(message, Assert.ThrowsExactly<PatternSearchException>(() => matcher.FindMatches(Hostile)).Message);
        Assert.AreEqual(message, Assert.ThrowsExactly<PatternSearchException>(() => matcher.FindFirstInRest(Hostile, 0)).Message);
    }

    [TestMethod]
    public void FindFirstInRest_Anchor_SeesTheTextStartWhereTheSearchDoes()
    {
        RipgrepMatcher matcher = Build(new MatcherOptions { Patterns = ["^b"], Multiline = true });

        Assert.AreEqual(new MatchSpan(1, 1), matcher.FindFirstInRest("ab", 1));
        Assert.IsEmpty(matcher.FindCapturesFrom("ab", 1));
        Assert.IsNull(matcher.FindFirstInRest("ab", 2));
    }

    [TestMethod]
    public void FindCapturesFrom_EmptyMatches_AlwaysMovesOnAndLeavesOutOneStraightAfterAMatch()
    {
        RipgrepMatcher matcher = Build(new MatcherOptions { Patterns = ["b*"] });

        Assert.AreEqual("0+0,1+2,4+0", string.Join(",", matcher.FindCapturesFrom("abbc", 0).Select(match => $"{match.Span.Index}+{match.Span.Length}")));
    }

    [TestMethod]
    public void FindInContext_MatchThatEndsAfterTheText_IsReportedAsAFailure()
    {
        // .NET 10 says that this matches three characters. Only what is written for -P goes to .NET whatever it repeats, and there it is refused.
        CompiledPattern compiled = new("(?:((?:x|)+?){2})", RegexOptions.CultureInvariant, new MatcherOptions { Pcre2 = true });

        PatternSearchException failure = Assert.ThrowsExactly<PatternSearchException>(() => compiled.FindInContext("ab", 0));

        Assert.AreEqual(DotNetFailed, failure.Message);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Search_DotNetThrows_IsReportedAsAFailure(bool pcre2)
    {
        CompiledPattern compiled = new("a", RegexOptions.CultureInvariant, new MatcherOptions { Pcre2 = pcre2 });

        // No text at all, and a start after its end, stand for .NET's own defects.
        Exception[] failures =
        [
            Assert.ThrowsExactly<PatternSearchException>(() => compiled.IsMatch(null!)),
            Assert.ThrowsExactly<PatternSearchException>(() => compiled.FindInContext("a", 2)),
        ];

        Assert.IsTrue(failures.All(failure => failure is { Message: DotNetFailed, InnerException: ArgumentException }));
    }
    [TestMethod]
    public void Find_NoPatterns_FindsNothing()
    {
        RipgrepMatcher matcher = Build(new MatcherOptions { Patterns = [], InvertMatch = true });

        Assert.IsNull(matcher.FindFirstInRest("a", 0));
        Assert.IsEmpty(matcher.FindCapturesFrom("a", 0));
        Assert.IsTrue(matcher.InvertsMatch);
        Assert.IsFalse(matcher.SearchesAcrossLines);
    }

    [TestMethod]
    public void Find_NullText_Throws()
    {
        RipgrepMatcher matcher = Build(new MatcherOptions { Patterns = ["a"] });

        Assert.ThrowsExactly<ArgumentNullException>(() => matcher.FindFirstInRest(null!, 0));
        Assert.ThrowsExactly<ArgumentNullException>(() => matcher.FindCapturesFrom(null!, 0));
    }

    private static RipgrepMatcher Build(MatcherOptions options) => RipgrepMatcher.Build(options);
}
