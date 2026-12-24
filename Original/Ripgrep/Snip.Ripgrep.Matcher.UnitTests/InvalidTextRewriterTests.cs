namespace Snip.Ripgrep.Matcher;

/// <summary>Pins what matches beside and at a byte that is not UTF-8, as measured with rg 16.0.0.</summary>
[TestClass]
public sealed class InvalidTextRewriterTests
{
    [TestMethod]
    [DataRow(".", false, "[^\\n\\uFFFF]")]
    [DataRow(".", true, "[^\\uFFFF]")]
    [DataRow("(?s:.).", false, "(?s:[^\\uFFFF])[^\\n\\uFFFF]")]
    [DataRow("\\W+\\D\\S", false, "[\\W-[\\uFFFF]]+[\\D-[\\uFFFF]][\\S-[\\uFFFF]]")]
    [DataRow("\\w\\d\\s", false, "\\w\\d\\s")]
    [DataRow("[^a]", false, "[^a-[\\uFFFF]]")]
    [DataRow("[a-z]", false, "[a-z]")]
    [DataRow("[^a-[b]]", false, "(?:(?!\\uFFFF)[^a-[b]])")]
    [DataRow("\\P{L}", false, "[\\P{L}-[\\uFFFF]]")]
    [DataRow("\\uFFFF", false, "[\\uFFFF-[\\uFFFF]]")]
    [DataRow("a\\.b", false, "a\\.b")]
    [DataRow("(?<!\\w)a(?!\\w)", false, "(?<![\\w\\uFFFF])a(?![\\w\\uFFFF])")]
    [DataRow("a\\B", false, "a(?:(?<!\\uFFFF)\\B(?!\\uFFFF))")]
    [DataRow("a\\b", false, "a\\b")]
    public void Rewrite_Expression_LeavesOutWhatStandsForInvalidBytes(string expression, bool isDotAll, string expected) =>
        Assert.AreEqual(expected, InvalidTextRewriter.Rewrite(expression, isDotAll, isPcre2: false));

    [TestMethod]
    [DataRow("a\\B", "a\\B")]
    [DataRow("(?!\\w)", "(?!\\w)")]
    [DataRow("a.(?# :)) )", "a[^\\n\\uFFFF](?# :)) )")]
    public void Rewrite_Pcre2_LeavesBoundariesAlone(string expression, string expected) =>
        Assert.AreEqual(expected, InvalidTextRewriter.Rewrite(expression, isDotAll: false, isPcre2: true));

    [TestMethod]
    [DataRow(".", "0,1,2,4,5")]
    [DataRow("[^a]", "0,2,4,5")]
    [DataRow("\\W", "4")]
    [DataRow("\\x{FFFD}", "")]
    [DataRow("^.*$", "")]
    [DataRow("f\\b", "2")]
    [DataRow("f\\B", "")]
    [DataRow("(?-u:.)", "0,1,2,3,4,5")]
    public void FindMatches_LineWithAnInvalidByte_MatchesOnlyCharacters(string pattern, string expected) =>
        Assert.AreEqual(expected, Starts(new MatcherOptions { Patterns = [pattern] }));

    [TestMethod]
    public void FindMatches_NoUnicode_MatchesTheByte() => Assert.AreEqual("0,1,2,3,4,5", Starts(new MatcherOptions { Patterns = ["."], NoUnicode = true }));

    [TestMethod]
    [DataRow(false, "")]
    [DataRow(true, "0")]
    public void FindMatches_WordBesideAnInvalidByte_IsAWordOnlyWithPcre2(bool pcre2, string expected) =>
        Assert.AreEqual(expected, Starts(new MatcherOptions { Patterns = ["caf"], WordRegexp = true, Pcre2 = pcre2 }));

    [TestMethod]
    public void FindMatches_FixedStringThatLooksLikeAFlag_IsNoFlag() =>
        Assert.AreEqual(string.Empty, Starts(new MatcherOptions { Patterns = ["(?-u"], FixedStrings = true }));

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, true)]
    public void SelectsLine_NothingButInvalidBytes_FollowsInvert(bool invertMatch, bool expected)
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["."], InvertMatch = invertMatch });

        Assert.AreEqual(expected, matcher.SelectsLine(SearchedText.Decode([0xFF, 0xFE])));
    }

    [TestMethod]
    public void FindFirstInRest_InvalidBytes_ArePassedOver()
    {
        SearchedText text = SearchedText.Decode([0xFF, 0x61]);

        Assert.AreEqual(1, RipgrepMatcher.Build(new MatcherOptions { Patterns = ["."] }).FindFirstInRest(text, 0)?.Index);
        Assert.IsNull(RipgrepMatcher.Build(new MatcherOptions { Patterns = [] }).FindFirstInRest(text, 0));
    }

    private static string Starts(MatcherOptions options) =>
        string.Join(',', RipgrepMatcher.Build(options).FindMatches(SearchedText.Decode([.. "caf"u8, 0xE9, .. " x"u8])).Select(match => match.Index));
}
