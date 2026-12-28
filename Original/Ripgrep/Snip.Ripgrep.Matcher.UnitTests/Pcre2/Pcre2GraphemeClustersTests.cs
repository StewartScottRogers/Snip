using System.Text;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary><c>\X</c>. Every expected value was measured with rg 16.0.0.</summary>
[TestClass]
public sealed class Pcre2GraphemeClustersTests
{
    // One character of each kind, in the order of Pcre2GraphemeKind.
    private static readonly string[] OfEachKind =
        ["a", "\r", "\n", "\u0001", "\u0300", "\u0903", "\u200D", "\u0600", "\u1100", "\u1160", "\u11A8", "\uAC00", "\uAC01", "\U0001F1E6", "\U0001F600"];

    // For each kind, the kinds that no cluster ends before when they follow it: '+' joins.
    private static readonly string[] Table =
    [
        "----+++--------",
        "--+------------",
        "---------------",
        "---------------",
        "----+++--------",
        "----+++--------",
        "----+++--------",
        "+---++++++++++-",
        "----+++-++-++--",
        "----+++--++----",
        "----+++---+----",
        "----+++--++----",
        "----+++---+----",
        "-------------+-",
        "----+++--------",
    ];

    [TestMethod]
    public void Joins_EveryPairOfKinds_AreThoseRgJoins()
    {
        string[] joined =
        [
            .. OfEachKind.Select(first => string.Concat(OfEachKind.Select(second => Pcre2GraphemeClusters.Joins(first + second, first.Length, 0) ? '+' : '-'))),
        ];

        CollectionAssert.AreEqual(Table, joined);
    }

    [TestMethod]
    public void KindOf_OneCharacterOfEachKind_IsThatKind()
    {
        Pcre2GraphemeKind[] kinds = [.. OfEachKind.Select(character => Pcre2GraphemeClusters.KindOf(Rune.GetRuneAt(character, 0).Value))];

        CollectionAssert.AreEqual(Enum.GetValues<Pcre2GraphemeKind>(), kinds);
    }

    // How many characters of each kind the first two planes have: a .NET with another version of Unicode than rg's would change them.
    [TestMethod]
    [DataRow(0x0000, "50182 1 1 105 1114 201 1 12 125 95 137 399 10773 0 342")]
    [DataRow(0x10000, "61341 0 0 28 748 177 0 16 0 5 0 0 0 26 3195")]
    public void KindOf_EveryCharacterOfAPlane_GivesAsManyOfEachKindAsRgHas(int first, string expected)
    {
        int[] counts = new int[OfEachKind.Length];
        for (int codePoint = first; codePoint <= first + 0xFFFF; codePoint++)
        {
            if (Rune.IsValid(codePoint))
            {
                counts[(int)Pcre2GraphemeClusters.KindOf(codePoint)]++;
            }
        }

        Assert.AreEqual(expected, string.Join(' ', counts));
    }

    [TestMethod]
    [DataRow("", "\\X", "ab\u0300c", "<a><b\u0300><c>")]
    [DataRow("", "\\X", "\U0001F1E6\U0001F1E7\U0001F1E8", "<\U0001F1E6\U0001F1E7\U0001F1E8>")]
    [DataRow("", "\\X", "\U0001F1E6\u0300", "<\U0001F1E6><\u0300>")]
    [DataRow("", "\\X", "\U0001F1E6\u200D", "<\U0001F1E6><\u200D>")]
    [DataRow("", "\\X", "\u0600\U0001F600", "<\u0600><\U0001F600>")]
    [DataRow("", "\\X", "\U0001F600\u0300\u200D\U0001F600", "<\U0001F600\u0300\u200D\U0001F600>")]
    [DataRow("", "\\X", "\U0001F600\u0903\u200D\U0001F600", "<\U0001F600\u0903\u200D><\U0001F600>")]
    [DataRow("", "\\X", "\U0001F600\u200D\u200D\U0001F600", "<\U0001F600\u200D\u200D><\U0001F600>")]
    [DataRow("", "\\X", "a\u200D\U0001F600", "<a\u200D><\U0001F600>")]
    [DataRow("", "\\X", "\u200D\U0001F600", "<\u200D><\U0001F600>")]
    [DataRow("", "(?<=\U0001F600)\\X", "\U0001F600\u200D\U0001F600", "<\u200D>")]
    [DataRow("", "(?<=\U0001F600)\\X", "\U0001F600\u0300\u200D\U0001F600", "<\u0300\u200D>")]
    [DataRow("", "^\\X{2}", "ab\r\n", "<ab>")]
    [DataRow("-U", "\\X", "\r\n", "<\r\n>")]
    [DataRow("", "^\\X+\U0001F600", "a\U0001F600\u200D\U0001F600", "<a\U0001F600>")]
    [DataRow("", "^\\X+\U0001F600", "ab\U0001F600\u200D\U0001F600", "<ab\U0001F600>")]
    [DataRow("", "^\\X+[\u200D\u0300]", "q\U0001F600\u0300\u200D\U0001F600z", "")]
    [DataRow("", "^\\X*\U0001F600", "\U0001F600\u200D\U0001F600", "<\U0001F600>")]
    [DataRow("", "^\\X+\u200D\U0001F600", "\U0001F600\u200D\U0001F600", "")]
    [DataRow("", "^\\X*\U0001F1E8", "\U0001F1E6\U0001F1E7\U0001F1E8", "")]
    [DataRow("", "^\\X++c", "abc", "")]
    [DataRow("", "^\\X+?c", "abcbc", "<abc>")]
    [DataRow("", "^\\X{0,2}c", "abc", "<abc>")]
    [DataRow("", "^\\X{2,}?$", "a\u0300bc", "<a\u0300bc>")]
    [DataRow("-r", "^(\\X*?)(\\X)$", "a\u0300b\u0300c", "<a\u0300b\u0300c|a\u0300b\u0300|c|>")]
    [DataRow("-r", "^(\\X+)(\\X)$", "\U0001F1E6\U0001F1E7\U0001F1E8", "")]
    [DataRow("-i", "\\X{2}", "a\u0300b", "<a\u0300b>")]
    [DataRow("--no-unicode", "\\X", "a\u0300", "<a><\u0300>")]
    [DataRow("-U --no-unicode", "\\X", "\r\n", "<\r\n>")]
    [DataRow("-U --no-unicode", "\\X", "\ra\n", "<\r><a><\n>")]
    public void Find_Clusters_AreRgs(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options.Length == 0 ? string.Empty : options, pattern, text));

    [TestMethod]
    [DataRow("(?<=\\X)a", "!3: length of lookbehind assertion is not limited")]
    [DataRow("(?<=a\\X?)a", "!3: length of lookbehind assertion is not limited")]
    [DataRow("[\\X]", "!5: escape sequence is invalid in character class")]
    public void Read_ClusterWhereItCannotStand_IsRefusedAsRgRefusesIt(string pattern, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(string.Empty, pattern, "a"));

    [TestMethod]
    public void Find_BytesThatAreNotUtf8_AreInNoCluster()
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["\\X"], Pcre2 = true });

        // A prepending character, which would take what follows, and then a byte that is no character.
        IEnumerable<int> starts = matcher.FindMatches(SearchedText.Decode([0xD8, 0x80, 0xFF, (byte)'a'])).Select(match => match.Index);

        CollectionAssert.AreEqual(new[] { 0, 2 }, starts.ToArray());
    }

    [TestMethod]
    public void Joins_HalfASurrogatePair_IsTakenAsAnyCharacter()
    {
        Assert.IsFalse(Pcre2GraphemeClusters.Joins("a\uD800", 1, 0));
        Assert.IsTrue(Pcre2GraphemeClusters.Joins("\uD800\u0300", 1, 0));
    }

    [TestMethod]
    public void Find_ClusterOfManyMarks_IsOneMatchAndIsGivenBackWhole()
    {
        string cluster = "a" + new string('\u0300', 100_000);

        Assert.AreEqual($"<{cluster}b>", Pcre2Run.Of(string.Empty, "^\\X+b", cluster + "b"));
    }

    [TestMethod]
    public void Find_TooMuchToGoThrough_GivesUp()
    {
        // Every place reads the rest of the text once: little for each attempt, 5 thousand million characters in all, so only the time limit
        // ends it. It is set far below what that takes, because a fast computer gets through it within the default 30 seconds.
        RipgrepMatcher matcher = BuildPcre2("\\Xz", TimeSpan.FromMilliseconds(50));
        string marks = new('\u0300', 100_000);

        PatternSearchException gaveUp = Assert.ThrowsExactly<PatternSearchException>(() => matcher.FindMatches(marks));

        Assert.AreEqual("PCRE2: error matching: match limit exceeded", gaveUp.Message);
    }

    [TestMethod]
    public void Find_ClustersReadAgainAndAgainInOneAttempt_ReachTheMatchLimit()
    {
        // The look-ahead reads to the end from every place within one attempt. The characters it reads count against that attempt's limit,
        // so it is given up long before any clock would.
        RipgrepMatcher matcher = BuildPcre2("^(?:(?=\\X).)*+(?!)", TimeSpan.FromHours(1));
        string marks = new('\u0300', 100_000);

        PatternSearchException gaveUp = Assert.ThrowsExactly<PatternSearchException>(() => matcher.FindMatches(marks));

        Assert.AreEqual("PCRE2: error matching: match limit exceeded", gaveUp.Message);
    }

    private static RipgrepMatcher BuildPcre2(string pattern, TimeSpan limit) =>
        RipgrepMatcher.Build(new MatcherOptions { Patterns = [pattern], Pcre2 = true, BacktrackingLimit = limit });
}
