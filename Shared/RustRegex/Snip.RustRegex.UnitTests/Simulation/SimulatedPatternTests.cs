using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.RustRegex.Simulation;

/// <summary>Pins what <see cref="SimulatedPattern"/> finds. What the regex crate's programs find for such patterns is measured with rg 16.0.0 and fd 10.5.2.</summary>
[TestClass]
public sealed class SimulatedPatternTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    /// <summary>Each match as where it starts and <c>&lt;$0|$1|$2&gt;</c>.</summary>
    [TestMethod]
    [DataRow("(?:|a|aab){0,2}b", "aabb", "0<aabb||>")]
    [DataRow("(?:|a|aab){2,4}b", "aabb", "0<aabb||>")]
    [DataRow("(?:|a){3}c", "aac", "0<aac||>")]
    [DataRow("(?:|a){2,}c", "aac", "0<aac||>")]
    [DataRow("(?:|a){2,}?c", "aaac", "0<aaac||>")]
    [DataRow("((?:x|)+?){2}", "ab", "0<||>,1<||>,2<||>")]
    [DataRow("(c||ab)+", "cab", "0<cab|ab|>")]
    [DataRow("(c?(|ab))+", "cab", "0<c|c|>,2<||>,3<||>")]
    [DataRow("(a|b*)*", "aabba", "0<aabba|a|>")]
    [DataRow("(?:(a)|(b)|)*", "ab", "0<ab|a|b>")]
    [DataRow("(^)*a", "a", "0<a||>")]
    [DataRow("(\\b){0,3}(a)", "ba", "1<a||a>")]
    [DataRow("(?:$|a)+", "aab", "0<aa||>,3<||>")]
    [DataRow("(?:a|)+\\B", "aaab \u00E9", "0<aaa||>")]
    [DataRow("(?:a|\\b(?<=\\w))*x", "x", "0<x||>")]
    [DataRow("(?<!(?:a))(?=b)(?i:B|)+", "cb", "1<b||>")]
    [DataRow("(?x) (?: a | ) # c\n + b", "aab", "0<aab||>")]
    [DataRow("x(?:|(?:c*\\b)+?){2}?a", "xa", "0<xa||>")]
    [DataRow("(?:.|)+?b", "\uD83D\uDE00b", "0<\uD83D\uDE00b||>")]
    public void Find_RepetitionOfWhatCanMatchNoText_FindsWhatTheRegexCrateDoes(string expression, string text, string expected) =>
        Assert.AreEqual(expected, Describe(SimulatedPattern.Read(expression, RegexOptions.CultureInvariant, Limit), text));

    [TestMethod]
    public void Find_IgnoreCase_MatchesEitherCase() =>
        Assert.AreEqual("0<AaB|a|>", Describe(SimulatedPattern.Read("(a|)+b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase, Limit), "AaB"));

    [TestMethod]
    public void Find_TextStartsLater_AnchorsSeeItThere()
    {
        SimulatedPattern pattern = SimulatedPattern.Read("(?:^|a)+b", RegexOptions.CultureInvariant, Limit);

        Assert.AreEqual(1, pattern.Find("cb", textStart: 1, start: 1)?.Index);
        Assert.IsNull(pattern.Find("cb", textStart: 0, start: 1));
    }

    [TestMethod]
    public void Find_StartsBetweenCharacters_NeverBetweenTheHalvesOfOne()
    {
        SimulatedPattern pattern = SimulatedPattern.Read("(?:\\B|x)+$", RegexOptions.CultureInvariant, Limit);

        Assert.IsNull(pattern.Find("\uD83D\uDE00b", textStart: 0, start: 0));
        Assert.AreEqual(2, pattern.Find("\uD83D\uDE00", textStart: 0, start: 0)?.Index);
    }

    [TestMethod]
    public void FindGroup_NameOrNumber_IsTheGroupsPlaceAndNullForNoGroup()
    {
        SimulatedMatch match = SimulatedPattern.Read("(?<x>a|)+(b)?", RegexOptions.CultureInvariant, Limit).Find("aa", textStart: 0, start: 0)!;

        Assert.AreEqual((0, 2), match.FindGroup("0"));
        Assert.AreEqual((1, 1), match.FindGroup("x"));
        Assert.IsNull(match.FindGroup("2"));
        Assert.IsNull(match.FindGroup("y"));
        Assert.IsNull(match.FindGroup("3"));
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
        Assert.AreEqual(isRead, SimulatedPattern.ReadIfNeeded(expression, RegexOptions.CultureInvariant, Limit) is not null);

    [TestMethod]
    [Timeout(10_000, CooperativeCancellation = true)]
    public void Read_CountsOfWhatIsRepeatedNoTimes_AreNotWrittenOut()
    {
        SimulatedPattern pattern = SimulatedPattern.Read("(?:(?:a{0}){1000000}){1000000}b", RegexOptions.CultureInvariant, Limit);

        Assert.AreEqual(1, pattern.Find("ab", textStart: 0, start: 0)?.Index);
    }

    [TestMethod]
    public void Find_LongerThanTheLimit_IsGivenUp()
    {
        SimulatedPattern pattern = SimulatedPattern.Read("(?:a|){1000}c", RegexOptions.CultureInvariant, TimeSpan.FromTicks(1));

        TimeoutException given = Assert.ThrowsExactly<TimeoutException>(() => pattern.Find(new string('a', 1000), textStart: 0, start: 0));

        Assert.AreEqual("one search with the pattern took longer than 1E-07 seconds", given.Message);
    }

    private static string Describe(SimulatedPattern pattern, string text)
    {
        List<string> found = [];
        int start = 0;
        int previousEnd = -1;
        while (start <= text.Length && pattern.Find(text, textStart: 0, start) is SimulatedMatch match)
        {
            // An empty match where the match before it ended is not another.
            if (match.Length > 0 || match.Index != previousEnd)
            {
                string groups = string.Join('|', new[] { "0", "1", "2" }.Select(group => match.FindGroup(group) is (int index, int length) ? text.Substring(index, length) : string.Empty));
                found.Add(string.Create(CultureInfo.InvariantCulture, $"{match.Index}<{groups}>"));
                previousEnd = match.Index + match.Length;
            }

            start = match.Length > 0 ? match.Index + match.Length : match.Index + 1;
        }

        return string.Join(',', found);
    }
}
