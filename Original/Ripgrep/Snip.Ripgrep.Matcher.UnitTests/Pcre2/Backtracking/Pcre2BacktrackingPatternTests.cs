namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>What the matcher that backtracks does beyond finding matches: its bounds, and the other ways it is asked.</summary>
[TestClass]
public sealed class Pcre2BacktrackingPatternTests
{
    private const string MatchLimit = "PCRE2: error matching: match limit exceeded";
    private const string StackLimit = "PCRE2: error matching: JIT stack limit reached";

    [TestMethod]
    [DataRow("(*THEN)(a+)+b", MatchLimit)]
    [DataRow("((?1)?)", StackLimit)]
    [DataRow("(?R)", StackLimit)]
    public void SelectsLine_WorkWithoutEnd_GivesUpWithRgsError(string pattern, string message)
    {
        RipgrepMatcher matcher = Build(pattern);

        PatternSearchException gaveUp = Assert.ThrowsExactly<PatternSearchException>(() => matcher.SelectsLine(new string('a', 40) + "!b"));

        Assert.AreEqual(message, gaveUp.Message);
    }

    [TestMethod]
    public void SelectsLine_MoreWaysBackThanKept_GivesUp()
    {
        RipgrepMatcher matcher = Build("(*THEN)(?:(?:()()()()()()()()()()()()()()()()a))*b");

        PatternSearchException gaveUp = Assert.ThrowsExactly<PatternSearchException>(() => matcher.SelectsLine(new string('a', 200_000) + "b"));

        Assert.AreEqual(StackLimit, gaveUp.Message);
    }

    [TestMethod]
    public void SelectsLine_PastTheTimeLimit_GivesUp()
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["(*THEN)(a+)+b"], Pcre2 = true, BacktrackingLimit = TimeSpan.Zero });

        PatternSearchException gaveUp = Assert.ThrowsExactly<PatternSearchException>(() => matcher.SelectsLine(new string('a', 40) + "!b"));

        Assert.AreEqual(MatchLimit, gaveUp.Message);
    }

    [TestMethod]
    public void SelectsLine_Cancelled_Stops()
    {
        using CancellationTokenSource source = new();
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["(*THEN)(a+)+b"], Pcre2 = true, Cancellation = source.Token });
        source.Cancel();

        Assert.ThrowsExactly<OperationCanceledException>(() => matcher.SelectsLine(new string('a', 40) + "!b"));
    }

    [TestMethod]
    public void Build_MoreRepetitionsThanAProgramHolds_IsRefused()
    {
        string pattern = "(*THEN)" + string.Concat(Enumerable.Repeat("\\R{65535}", 8));

        RipgrepPatternException refused = Assert.ThrowsExactly<RipgrepPatternException>(() => Build(pattern));

        Assert.Contains("snip search does not support a pattern that repeats this much", refused.ErrorText);
    }

    [TestMethod]
    public void SelectsLine_BytesThatAreNotUtf8_AreInNoClass()
    {
        RipgrepMatcher matcher = Build("(*THEN)a.b");

        Assert.IsFalse(matcher.SelectsLine(SearchedText.Decode([(byte)'a', 0xFF, (byte)'b'])));
        Assert.IsTrue(matcher.SelectsLine("a\uFFFFb"));
    }

    [TestMethod]
    public void FindFirstInRest_TakesTheTextToStartThere()
    {
        RipgrepMatcher matcher = Build("(*THEN)^\\bb");

        Assert.AreEqual(new MatchSpan(1, 1), matcher.FindFirstInRest("ab", 1));
        Assert.IsNull(matcher.FindFirstInRest("ab", 0));
    }

    [TestMethod]
    [DataRow("(*THEN)(?<n>a)|b", "a", "n", 0)]
    [DataRow("(*THEN)(?<n>a)|b", "a", "0", 0)]
    public void FindGroup_ByNameOrNumber_GivesWhatItCaptured(string pattern, string text, string group, int index)
    {
        CapturedMatch match = Build(pattern).FindCaptures(text)[0];

        Assert.AreEqual(new MatchSpan(index, 1), match.FindGroup(group));
    }

    [TestMethod]
    [DataRow("1", "b")]
    [DataRow("2", "a")]
    [DataRow("m", "a")]
    public void FindGroup_NoCaptureOrNoSuchGroup_GivesNull(string group, string text)
    {
        CapturedMatch match = Build("(*THEN)(?<n>a)|b").FindCaptures(text)[0];

        Assert.IsNull(match.FindGroup(group));
    }

    [TestMethod]
    public void SelectsLine_CallsInOneAnotherWithoutGreatestLength_IsRefusedInALookBehind()
    {
        RipgrepPatternException refused = Assert.ThrowsExactly<RipgrepPatternException>(() => Build("(?<=(?1))b(?(DEFINE)(a(?2))((?1)?))"));

        Assert.Contains("length of lookbehind assertion is not limited", refused.ErrorText);
    }

    [TestMethod]
    public void Build_MoreCallsInOneAnotherThanAreMeasured_AreWithoutGreatestLength()
    {
        string calls = string.Concat(Enumerable.Range(2, 1100).Select(next => $"((?{next}))"));

        RipgrepPatternException refused = Assert.ThrowsExactly<RipgrepPatternException>(() => Build($"(?<=(?1))b(?(DEFINE){calls}(a))"));

        Assert.Contains("length of lookbehind assertion is not limited", refused.ErrorText);
    }

    [TestMethod]
    public void SelectsLine_BytesThatAreNotUtf8_ArePassedOverForTheFirstByte()
    {
        RipgrepMatcher matcher = Build("(*COMMIT)a");

        Assert.IsTrue(matcher.SelectsLine(SearchedText.Decode([0xFF, (byte)'a'])));
    }

    private static RipgrepMatcher Build(string pattern) => RipgrepMatcher.Build(new MatcherOptions { Patterns = [pattern], Pcre2 = true });
}
