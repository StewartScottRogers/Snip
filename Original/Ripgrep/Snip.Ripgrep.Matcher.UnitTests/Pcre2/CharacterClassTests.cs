namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What matches in a text with a byte that is not UTF-8 and a character past U+FFFF, as measured with rg 16.0.0.</summary>
[TestClass]
public sealed class CharacterClassTests
{
    [TestMethod]
    [DataRow(".", "0,1,2,4,5")]
    [DataRow("[^a]", "0,2,4,5")]
    [DataRow("\\W", "4")]
    [DataRow("[\\x{FFF0}-\\x{1F600}]", "")]
    public void Write_BasicTextWithInvalidBytes_MatchesOnlyCharacters(string pattern, string expected) => AssertStarts(expected, pattern, [.. "caf"u8, 0xE9, .. " x"u8]);

    [TestMethod]
    [DataRow(".", "0,1,2,4,5,7")]
    [DataRow("[^a]", "0,2,4,5,7")]
    [DataRow("\\W", "4,5")]
    [DataRow("[\\x{FFF0}-\\x{1F600}]", "5")]
    [DataRow("\\x{FFFF}", "")]
    [DataRow("\\x{1F600}", "5")]
    [DataRow("\\pL", "0,1,2,7")]
    [DataRow("caf.", "")]
    [DataRow("[^\\W]x", "")]
    [DataRow("\\Bx", "")]
    [DataRow("f\\b", "2")]
    public void Write_TextWithInvalidBytes_MatchesOnlyCharacters(string pattern, string expected) =>
        AssertStarts(expected, pattern, [.. "caf"u8, 0xE9, .. " \U0001F600x"u8]);

    // Between the halves of a character there is no match. rg finds one between the bytes of a character (BL-755).
    [TestMethod]
    [DataRow("x*", "0,2,3")]
    [DataRow("", "0,2,3")]
    [DataRow("\\G", "0,2,3")]
    [DataRow("\\Gb?", "0,2,3")]
    public void Write_EmptyMatch_IsNeverInsideACharacter(string pattern, string expected)
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = [pattern], Pcre2 = true });

        Assert.AreEqual(expected, string.Join(',', matcher.FindMatches("\U0001F600a").Select(match => match.Index)));
    }

    private static void AssertStarts(string expected, string pattern, byte[] text)
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = [pattern], Pcre2 = true });

        Assert.AreEqual(expected, string.Join(',', matcher.FindMatches(SearchedText.Decode(text)).Select(match => match.Index)));
    }
}
