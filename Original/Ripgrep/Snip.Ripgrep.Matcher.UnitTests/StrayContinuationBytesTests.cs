namespace Snip.Ripgrep.Matcher;

/// <summary>Word boundaries beside stray continuation bytes. The places are those rg 16.0.0 gives.</summary>
[TestClass]
public sealed class StrayContinuationBytesTests
{
    private static readonly byte[] AfterLetter = [(byte)'a', 0x80, (byte)'b'];
    private static readonly byte[] TwoAfterTwoByteLetter = [0xC3, 0xA9, 0x80, 0x80, (byte)'x'];
    private static readonly byte[] ThreeAfterTwoByteLetter = [0xC3, 0xA9, 0x80, 0x80, 0x80, (byte)'x'];
    private static readonly byte[] AfterSpace = [(byte)' ', 0x80, (byte)'a'];
    private static readonly byte[] AfterSupplementaryLetter = [0xF0, 0x90, 0x90, 0x80, 0x80, (byte)'a'];

    [TestMethod]
    [DataRow(@"\b", "a-b", "0,1,3")]
    [DataRow(@"\B", "a-b", "2")]
    [DataRow(@"\b", "two", "0,1,2,4")]
    [DataRow(@"\B", "two", "3")]
    [DataRow(@"\b", "three", "0,1,2,3,4,5")]
    [DataRow(@"\B", "three", "")]
    [DataRow(@"\b", "space", "2,3")]
    [DataRow(@"\B", "space", "0")]
    [DataRow(@"\b", "supplementary", "0,2,3,4")]
    [DataRow(@"\b{start-half}", "a-b", "0")]
    [DataRow(@"\b{end-half}", "a-b", "3")]
    [DataRow(@"\b{start}", "space", "2")]
    [DataRow(@"\b{end}", "a-b", "1,3")]
    public void Boundary_BesideStrayBytes_HoldsWhereRgSaysItDoes(string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Starts(new MatcherOptions { Patterns = [pattern] }, Bytes(text)));

    [TestMethod]
    [DataRow("a-b", "b", "")]
    [DataRow("space", "a", "2")]
    [DataRow("three", "x", "")]
    public void WordRegexp_BehindStrayBytes_LooksAtTheCharacterBeforeThem(string text, string pattern, string expected) =>
        Assert.AreEqual(expected, Starts(new MatcherOptions { Patterns = [pattern], WordRegexp = true }, Bytes(text)));

    [TestMethod]
    [DataRow(@"[^x]", "0,2")]
    [DataRow(@".", "0,2")]
    [DataRow(@"\W", "")]
    [DataRow(@"\b.", "0")]
    public void Atom_OnAStrayByte_MatchesNothing(string pattern, string expected) =>
        Assert.AreEqual(expected, Starts(new MatcherOptions { Patterns = [pattern] }, AfterLetter));

    [TestMethod]
    public void EmptyBoundaries_InsideACharacter_AreNotFoundThere()
    {
        Assert.IsFalse(RipgrepMatcher.Build(new MatcherOptions { Patterns = [@"\b{end-half}"] }).MatchesEmptyAnywhere);
        Assert.IsTrue(RipgrepMatcher.Build(new MatcherOptions { Patterns = ["x*"] }).MatchesEmptyAnywhere);
    }

    [TestMethod]
    public void Slice_TextWithStrayBytes_KeepsThemReadPast()
    {
        SearchedText line = SearchedText.Decode([(byte)'z', (byte)'\n', .. AfterLetter]).Slice(2, 5);

        Assert.AreEqual(SearchedText.Decode(AfterLetter), line);
    }

    [TestMethod]
    public void FindFirstInRest_TextWithStrayBytes_SearchesItAsMarked() =>
        Assert.AreEqual(new MatchSpan(2, 0), RipgrepMatcher.Build(new MatcherOptions { Patterns = [@"\B"] }).FindFirstInRest(SearchedText.Decode(AfterLetter), 0));

    [TestMethod]
    public void Slice_TextWithoutStrayBytes_IsThePartAlone() => Assert.AreEqual(SearchedText.FromString("b"), SearchedText.FromString("abc").Slice(1, 2));

    [TestMethod]
    public void Decode_StrayByteWithNothingBeforeItToReadPastTo_MarksNone() =>
        Assert.IsNull(SearchedText.Decode([0x80, (byte)'a', 0xFF, 0x80, 0xC0, 0x80, 0xE2, 0x82]).CharactersWithStraysMarked);

    private static byte[] Bytes(string text) => text switch
    {
        "a-b" => AfterLetter,
        "two" => TwoAfterTwoByteLetter,
        "three" => ThreeAfterTwoByteLetter,
        "space" => AfterSpace,
        _ => AfterSupplementaryLetter,
    };

    private static string Starts(MatcherOptions options, byte[] bytes) =>
        string.Join(',', RipgrepMatcher.Build(options).FindMatches(SearchedText.Decode(bytes)).Select(match => match.Index));
}
