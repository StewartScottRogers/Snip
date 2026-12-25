using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher.Simulation;

/// <summary>Pins what repetitions of what can match no text find. Every expected match is measured with rg 16.0.0.</summary>
[TestClass]
public sealed class SimulatedPatternTests
{
    /// <summary>Each match as where it starts and <c>&lt;$0|$1|$2&gt;</c>.</summary>
    [TestMethod]
    [DataRow("(?:|a|aab){0,2}b", "aabb", "0<aabb||>")]
    [DataRow("(?:|a|aab){2,4}b", "aabb", "0<aabb||>")]
    [DataRow("(?:|a|aab){1,3}b", "aabb", "0<aabb||>")]
    [DataRow("(?:|a){3}c", "aac", "0<aac||>")]
    [DataRow("(?:|a){2,}c", "aac", "0<aac||>")]
    [DataRow("(?:|a){2,}?c", "aaac", "0<aaac||>")]
    [DataRow("()+?c|", "ac", "0<||>,1<c||>")]
    [DataRow("((?:x|)+?){2}", "ab", "0<||>,1<||>,2<||>")]
    [DataRow("(a|b??)+?c", "abac", "0<abac|a|>")]
    [DataRow("(c||ab)+", "cab", "0<cab|ab|>")]
    [DataRow("(c?(|ab))+", "cab", "0<c|c|>,2<||>,3<||>")]
    [DataRow("(a|b*)*", "aabba", "0<aabba|a|>")]
    [DataRow("(?:(a)|(b)|)*", "ab", "0<ab|a|b>")]
    [DataRow("(?P<x>a|)*(b)", "aab", "0<aab|a|b>")]
    [DataRow("(^)*a", "a", "0<a||>")]
    [DataRow("(\\b){0,3}(a)", "ba", "1<a||a>")]
    [DataRow("(?:\\b|a)+b", "ab aab", "0<ab||>,3<aab||>")]
    [DataRow("(?:$|a)+", "aab", "0<aa||>,3<||>")]
    [DataRow("(?:a|)+\\B", "aaab \u00E9", "0<aaa||>")]
    [DataRow("(?:a|\\b{end})*x", "x", "0<x||>")]
    [DataRow("(?i:A|)+b", "aAb", "0<aAb||>")]
    [DataRow("(?x) (?: a | ) # c\n + b", "aab", "0<aab||>")]
    [DataRow("x(?:|(?:c*\\b)+?){2}?a", "xa", "0<xa||>")]
    [DataRow("(?:((?:\\B?[^a])*?(?:|))?)*?$", "xc_", "0<xc_|xc_|>")]
    [DataRow("((?:x|)+?)*(?:x|)*?|", "x", "0<x|x|>")]
    [DataRow("(?:.|)+?b", "\uD83D\uDE00b", "0<\uD83D\uDE00b||>")]
    public void FindCaptures_RepetitionOfWhatCanMatchNoText_FindsWhatRipgrepDoes(string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Describe(new MatcherOptions { Patterns = [pattern] }, text));

    [TestMethod]
    public void FindCaptures_IgnoreCase_MatchesEitherCase() =>
        Assert.AreEqual("0<AaB|a|>", Describe(new MatcherOptions { Patterns = ["(a|)+b"], Case = CaseMode.Insensitive }, "AaB"));

    [TestMethod]
    public void FindCaptures_WordRegexp_LooksAroundEachMatch() =>
        Assert.AreEqual("4<a||>", Describe(new MatcherOptions { Patterns = ["(?:a|)+"], WordRegexp = true }, "aab a"));

    [TestMethod]
    [DataRow("ab", "0<ab||>")]
    [DataRow("abc", "")]
    public void FindCaptures_LineRegexp_MatchesTheWholeLine(string text, string expected) =>
        Assert.AreEqual(expected, Describe(new MatcherOptions { Patterns = ["(?:a|b*)*"], LineRegexp = true }, text));

    [TestMethod]
    public void FindCaptures_Multiline_MatchesAcrossLines() =>
        Assert.AreEqual("0<a\na\nb||>", Describe(new MatcherOptions { Patterns = ["(?:a|\\n|)+b"], Multiline = true }, "a\na\nb"));

    [TestMethod]
    public void FindCaptures_CrLf_TakesACarriageReturnForTheEndOfALine() =>
        Assert.AreEqual("0<aab||>", Describe(new MatcherOptions { Patterns = ["(?:a|^)+b$"], LineTerminator = LineTerminator.CarriageReturnLineFeed }, "aab"));

    [TestMethod]
    public void FindCaptures_InvalidByte_IsNotMatched() =>
        Assert.AreEqual("0<a||>,2<a||>", Describe(new MatcherOptions { Patterns = ["(?:[^b]|)+a|a"] }, SearchedText.Decode([.. "a"u8, 0x80, .. "ab"u8])));

    [TestMethod]
    public void FindFirstInRest_Anchor_SeesTheTextStartWhereTheSearchDoes()
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["(?:^|a)+b"] });

        Assert.AreEqual(new MatchSpan(1, 1), matcher.FindFirstInRest("cb", 1));
        Assert.IsNull(matcher.FindFirstInRest("cb", 0));
        Assert.IsEmpty(matcher.FindCapturesFrom("cb", 1));
    }

    [TestMethod]
    public void Find_StartsBetweenCharacters_NeverBetweenTheHalvesOfOne()
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["(?:\\B|x)+$"] });

        // After the first half stands no match, and so none is looked for there.
        Assert.IsNull(matcher.FindFirstInRest("\uD83D\uDE00b", 0));
        Assert.AreEqual(new MatchSpan(2, 0), matcher.FindFirstInRest("\uD83D\uDE00", 0));
    }

    [TestMethod]
    public void FindGroup_NameOrNumberOfNoGroup_IsNull()
    {
        CapturedMatch match = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["(?P<x>a|)+"] }).FindCaptures("aa").Single();

        Assert.AreEqual(new MatchSpan(0, 2), match.FindGroup("0"));
        Assert.AreEqual(new MatchSpan(1, 1), match.FindGroup("x"));
        Assert.IsNull(match.FindGroup("y"));
        Assert.IsNull(match.FindGroup("2"));
        Assert.IsNull(match.FindGroup(int.MaxValue.ToString(CultureInfo.InvariantCulture)));
    }

    [TestMethod]
    [DataRow("(?:a|)+b", true)]
    [DataRow("a*(b)", false)]
    [DataRow("(?:ab)+", false)]
    [DataRow("(?:a?b)*", false)]
    [DataRow("(?:a?)*", true)]
    [DataRow("^*a", true)]
    [DataRow("(?x:(a|) # one\n * b)", true)]
    public void ReadIfNeeded_Expression_IsReadOnlyWhenItRepeatsWhatCanMatchNoText(string expression, bool isRead) =>
        Assert.AreEqual(isRead, SimulatedPattern.ReadIfNeeded(expression, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(30)) is not null);

    [TestMethod]
    public void SelectsLine_LineThatDotNetFindsNoMatchIn_IsSelected() =>
        Assert.IsTrue(RipgrepMatcher.Build(new MatcherOptions { Patterns = ["x(?:|(?:c*\\b)+?){2}?a"] }).SelectsLine("xa"));

    [TestMethod]
    public void Find_ManyWaysToMatch_TakesTimeLinearInTheText()
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["(?:(?:a|)*(?:a|)*)*c"], WordRegexp = true });

        Assert.IsFalse(matcher.SelectsLine(new string('a', 5000)));
    }

    [TestMethod]
    public void Find_LongerThanTheLimit_IsGivenUp()
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["(?:a|){1000}c"], BacktrackingLimit = TimeSpan.FromTicks(1) });

        PatternSearchException given = Assert.ThrowsExactly<PatternSearchException>(() => matcher.FindFirstInRest(new string('a', 1000), 0));

        Assert.AreEqual("one search with the pattern took longer than 1E-07 seconds", given.Message);
    }

    [TestMethod]
    public void Find_SeveralThreads_FindTheSame()
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["(c||ab)+"] });

        ParallelQuery<string> found = ParallelEnumerable.Range(0, 200).Select(_ => string.Join(",", matcher.FindCaptures("cabxab").Select(match => match.Span.Length)));

        Assert.IsTrue(found.All(lengths => lengths == "3,0,0,0"), string.Join(" ", found.Distinct()));
    }

    private static string Describe(MatcherOptions options, SearchedText text)
    {
        StringBuilder found = new();
        foreach (CapturedMatch match in RipgrepMatcher.Build(options).FindCaptures(text))
        {
            string groups = string.Join('|', new[] { "0", "1", "2" }.Select(group => match.FindGroup(group) is MatchSpan span ? text.Characters.Substring(span.Index, span.Length) : string.Empty));
            found.Append(found.Length > 0 ? "," : string.Empty).Append(CultureInfo.InvariantCulture, $"{match.Span.Index}<{groups}>");
        }

        return found.ToString();
    }
}
