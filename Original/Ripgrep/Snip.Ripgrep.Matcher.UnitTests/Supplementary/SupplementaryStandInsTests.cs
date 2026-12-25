using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher.Supplementary;

/// <summary>What matches in text with characters past U+FFFF, as measured with rg 16.0.0 (<c>rg -o</c>).</summary>
[TestClass]
public sealed class SupplementaryStandInsTests
{
    private const string Smile = "\U0001F600";

    [TestMethod]
    [DataRow(".", "a\U0001F600b", "a|\U0001F600|b")]
    [DataRow("[^a]", "a\U0001F600b", "\U0001F600|b")]
    [DataRow("\\W", "a\U0001F600\U00010400", "\U0001F600")]
    [DataRow("\\w+", "a\U00010400\U0001F600\u00E9\U0001D7CE", "a\U00010400|\u00E9\U0001D7CE")]
    [DataRow("\\d", "1\U0001D7CE\U0001F600", "1|\U0001D7CE")]
    [DataRow("\\D", "1\U0001D7CE\U0001F600", "\U0001F600")]
    [DataRow("\\S+", "\U0001F600 a", "\U0001F600|a")]
    [DataRow("\\pS", "a\U0001F600\U00010400", "\U0001F600")]
    [DataRow("\\PS", "a\U0001F600\U00010400", "a|\U00010400")]
    [DataRow("\\p{Lt}", "a\U0001F600", "")]
    [DataRow("\\p{IsGreek}", "a\U00010400", "")]
    [DataRow("[\\w ]+", "a \U00010400\U0001F600", "a \U00010400")]
    [DataRow("[^\\W]", "a\U0001F600\U00010400", "a|\U00010400")]
    [DataRow("[^\\Wa]", "a\U0001F600\U00010400", "\U00010400")]
    [DataRow("[^\U0001F600]", "a\U0001F600\U0001F601", "a|\U0001F601")]
    [DataRow("[\U0001F600-\U0001F602]+", "\U0001F600\U0001F601\U0001F603", "\U0001F600\U0001F601")]
    [DataRow("[a-\U0001F600]", "a\U0001F600\U0001F601", "a|\U0001F600")]
    [DataRow("[^[^\\wa]b]", "ab\U00010400\U0001F600", "a|\U00010400")]
    [DataRow("[^[^\\w\U0001F600]\U00010400]", "ab\U00010400\U0001F600", "a|b|\U0001F600")]
    [DataRow("[[:^alpha:]\U00010400]", "a\U0001F600\U00010400", "\U0001F600|\U00010400")]
    [DataRow("[^\\x{0}-\\x{FFFF}]", "a\U0001F600", "\U0001F600")]
    [DataRow("\U0001F600+", "\U0001F600\U0001F600a", "\U0001F600\U0001F600")]
    [DataRow("(?x)\U0001F600 +", "\U0001F600\U0001F600a", "\U0001F600\U0001F600")]
    [DataRow("(?i)\U00010400.", "\U00010400\U00010428", "\U00010400\U00010428")]
    [DataRow("(?i)[\U00010400]", "\U00010400\U00010428\U0001F600", "\U00010400|\U00010428")]
    [DataRow("(?i)\\p{Lu}", "aA\U00010428\U0001F600", "a|A|\U00010428")]
    [DataRow("(?i)[^\\p{Lu}]", "aA\U00010428\U0001F600", "\U0001F600")]
    [DataRow("(?i)\\P{Lu}", "aA\U00010428\U0001F600", "\U0001F600")]
    [DataRow("(?i)[\\P{Lu}x]", "aA\U00010428\U0001F600x", "\U0001F600|x")]
    [DataRow("\\Ba", "\U0001F600a\U0001F600", "")]
    [DataRow(".*?b", "a\U0001F600b\U0001F600b", "a\U0001F600b|\U0001F600b")]
    [DataRow("(?:.|x)*", "\U0001F600x\U0001F600", "\U0001F600x\U0001F600")]
    [DataRow("(?:a|\\W*)+", "a\U0001F600\u00E9", "a\U0001F600|")]
    public void FindMatches_CharactersPastTheBasicPlane_AreOneEach(string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Find(new MatcherOptions { Patterns = [pattern] }, text));

    [TestMethod]
    [DataRow("a", "a\U00010400 a\U0001F600", "a")]
    [DataRow("\U0001F600", "\U00010400\U0001F600 \U0001F600", "\U0001F600")]
    public void FindMatches_WordRegexp_KnowsLettersPastTheBasicPlane(string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Find(new MatcherOptions { Patterns = [pattern], WordRegexp = true }, text));

    [TestMethod]
    [DataRow(".", false, "0,1,4")]
    [DataRow("a", true, "0")]
    [DataRow("\U0001F600", true, "4")]
    [DataRow("(?-u:.)", false, "0,1,2,3,4,5")]
    [DataRow("a|\U0001F600", false, "0,1,4")]
    public void FindMatches_InvalidByteToo_MatchesOnlyCharacters(string pattern, bool wordRegexp, string expected)
    {
        // The invalid byte is at 3, and a space keeps it from the last character for -w.
        byte[] text = [.. "a\U0001F600"u8, 0xFF, .. (wordRegexp ? " "u8 : ""u8), .. "\U0001F600"u8];
        int shift = wordRegexp ? 1 : 0;

        IReadOnlyList<MatchSpan> matches = RipgrepMatcher.Build(new MatcherOptions { Patterns = [pattern], WordRegexp = wordRegexp }).FindMatches(SearchedText.Decode(text));

        Assert.AreEqual(expected, string.Join(',', matches.Select(match => match.Index - (match.Index > 3 ? shift : 0))));
    }

    [TestMethod]
    public void FindCaptures_Groups_LieInTheTextGiven()
    {
        CapturedMatch match = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["(?<first>.)(.)(x)?"] }).FindCaptures($"{Smile}{Smile}")[0];

        Assert.AreEqual(new MatchSpan(0, 4), match.Span);
        Assert.AreEqual(new MatchSpan(0, 2), match.FindGroup("first"));
        Assert.AreEqual(new MatchSpan(2, 2), match.FindGroup("2"));
        Assert.IsNull(match.FindGroup("3"));
    }

    [TestMethod]
    public void FindCapturesFrom_APlaceAfterSuchCharacters_StartsThere()
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["."] });

        Assert.AreEqual("4,6", string.Join(',', matcher.FindCapturesFrom($"{Smile}{Smile}{Smile}a", 4).Select(match => match.Span.Index)));
    }

    [TestMethod]
    public void FindFirstInRest_WholeText_FindsTheNextMatch()
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["\\W\\n"], Multiline = true });
        SearchedText text = $"{Smile}\na{Smile}\nb";

        Assert.AreEqual(new MatchSpan(0, 3), matcher.FindFirstInRest(text, 0));
        Assert.AreEqual(new MatchSpan(4, 3), matcher.FindFirstInRest(text, 3));
        Assert.IsNull(matcher.FindFirstInRest(text, 7));
    }

    [TestMethod]
    [DataRow("[^a]$", "x\U0001F600", true)]
    [DataRow("^.$", "\U0001F600", true)]
    [DataRow("^..$", "\U0001F600", false)]
    public void SelectsLine_CharactersPastTheBasicPlane_CountsEachAsOne(string pattern, string line, bool expected) =>
        Assert.AreEqual(expected, RipgrepMatcher.Build(new MatcherOptions { Patterns = [pattern] }).SelectsLine(line));

    [TestMethod]
    public void FindMatches_PatternThatBacktracksWithoutEnd_IsStillFinishedInLinearTime()
    {
        MatcherOptions options = new() { Patterns = ["(\\W+\\W+)+c|b"], LinearFallbackLimit = TimeSpan.FromMilliseconds(50) };

        Assert.AreEqual("b", Find(options, string.Concat(Enumerable.Repeat(Smile, 40)) + "b"));
    }

    // Half a character alone, which no file gives. MSTest does not keep one in a data row.
    [TestMethod]
    public void FindMatches_HalfACharacter_IsACharacter()
    {
        MatcherOptions options = new() { Patterns = ["."] };

        Assert.AreEqual("\uD83D", Find(options, "\uD83D"));
        Assert.AreEqual("a|\uDE00|b", Find(options, "a\uDE00b"));
    }

    [TestMethod]
    [DataRow("a[b-d]\\.\\u0041|(?:e)+$", true)]
    [DataRow("\\U0001F600", true)]
    [DataRow(".", false)]
    [DataRow("(?i)\\U0001F600", false)]
    public void For_ExpressionThatNeedsNone_IsNull(string expression, bool needsNone) =>
        Assert.AreEqual(needsNone, SupplementaryStandIns.For(expression, RegexOptions.None) is null);

    // There are 2,048 surrogates to stand for kinds of characters, one of which is for all those the expression does not name.
    [TestMethod]
    [DataRow(2047, false)]
    [DataRow(2048, true)]
    public void For_CharactersToTellApart_AreNoMoreThanSurrogates(int characters, bool isNull) =>
        Assert.AreEqual(isNull, SupplementaryStandIns.For("." + Written(characters), RegexOptions.None) is null);

    [TestMethod]
    public void For_VeryManyCharacters_IsGivenUpEarly() => Assert.IsNull(SupplementaryStandIns.For("." + Written(5_000), RegexOptions.None));

    [TestMethod]
    public void For_ExpressionThatWouldBecomeTooLong_IsNull() =>
        Assert.IsNull(SupplementaryStandIns.For(string.Concat(Enumerable.Repeat("\\w\\U0001F600", 300_000)), RegexOptions.None));

    [TestMethod]
    public void FindMatches_MoreCharactersThanSurrogates_StillFindsEach()
    {
        string[] characters = [.. Enumerable.Range(0x20000, 2_100).Select(char.ConvertFromUtf32), "x\\W"];

        Assert.AreEqual(characters[7], Find(new MatcherOptions { Patterns = characters }, "a" + characters[7]));
    }

    private static string Written(int characters)
    {
        StringBuilder written = new();
        for (int index = 0; index < characters; index++)
        {
            written.Append(CultureInfo.InvariantCulture, $"\\U{0x20000 + index:X8}");
        }

        return written.ToString();
    }

    private static string Find(MatcherOptions options, string text) =>
        string.Join('|', RipgrepMatcher.Build(options).FindMatches(text).Select(match => text.Substring(match.Index, match.Length)));
}
