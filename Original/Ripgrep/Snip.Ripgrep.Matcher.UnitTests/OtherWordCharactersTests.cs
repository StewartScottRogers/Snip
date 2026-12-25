using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher;

/// <summary>What matches in text with word characters that .NET takes for none, as measured with rg 16.0.0 (<c>rg -o</c>).</summary>
[TestClass]
public sealed class OtherWordCharactersTests
{
    [TestMethod]
    public void HasOtherWordCharacters_EachCharacter_TellsThoseThatDotNetHasNotInItsWords()
    {
        CharacterSet words = UnicodeSets.Perl('w', isUnicode: true);
        CharacterSet dotNet = CharacterSet.Of(new[] { "L", "Mn", "Nd", "Pc" }.SelectMany(name => UnicodeSets.Property(name, isNegated: false).Ranges));
        int[] codes = [.. Enumerable.Range(0, 0x40000).Concat(Enumerable.Range(0xE0000, 0x1000)).Where(code => code is < 0xD800 or > 0xDFFF)];

        int[] wrong = [.. codes.Where(code => SearchedText.FromString(char.ConvertFromUtf32(code)).HasOtherWordCharacters != (words.Contains(code) && (code > char.MaxValue || !dotNet.Contains(code))))];

        Assert.IsEmpty(wrong);
        Assert.HasCount(392, codes.Where(code => code <= char.MaxValue && SearchedText.FromString(char.ConvertFromUtf32(code)).HasOtherWordCharacters));
    }

    [TestMethod]
    [DataRow("", false)]
    [DataRow("plain \u00E9", false)]
    [DataRow("\u4E00 \u201C\U0001F600\U0001F601", false)]
    [DataRow("\u4E00 \U0001F600\U00010400", true)]
    [DataRow("a\u0903", true)]
    public void HasOtherWordCharacters_Text_LooksThroughAllOfIt(string text, bool expected) => Assert.AreEqual(expected, SearchedText.FromString(text).HasOtherWordCharacters);

    [TestMethod]
    [DataRow("\\w+", "a\u0903b \u2160-\u24B6", "a\u0903b|\u2160|\u24B6")]
    [DataRow("\\W", "a\u0903 \u2160", " ")]
    [DataRow("[\\w.]+", "\u2160.\u0903 ", "\u2160.\u0903")]
    [DataRow("[\\W\\p{Mc}]", "a\u0903 \u2160", "\u0903| ")]
    [DataRow("[^\\W\\d_]+", "\u21601\u0903_", "\u2160|\u0903")]
    [DataRow("(?i)[\\W\u24B6]", "a \u24D0\u24D1", " |\u24D0")]
    [DataRow("\\b.", "\u0903a \u2160", "\u0903| |\u2160")]
    [DataRow("\\Ba", "\u0903a a \U00010400a", "a|a")]
    [DataRow("\\b\\S+\\b", "\U00010400\U0001F600 \U0001F600\u2160", "\U00010400|\u2160")]
    [DataRow("a\\b", "a\U00010400 a\U0001F600", "a")]
    [DataRow("\\bx|\U0001F600", "\U00010400x x\U0001F600", "x|\U0001F600")]
    [DataRow("(?x) a \\b ", "a\u0903 a", "a")]
    [DataRow("\\b{start}\\S", "\u2160a \u0903b", "\u2160|\u0903")]
    [DataRow("\\\\w", "\\w\u0903", "\\w")]
    public void FindMatches_OtherWordCharacters_ArePartOfWords(string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Find(new MatcherOptions { Patterns = [pattern] }, text));

    [TestMethod]
    [DataRow("a", "a\u0903 a \u2160a", "a")]
    [DataRow("\u2160", "\u2160\u2160 \u2160", "\u2160")]
    public void FindMatches_WordRegexp_SeesThemBesideAMatch(string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Find(new MatcherOptions { Patterns = [pattern], WordRegexp = true }, text));

    [TestMethod]
    [DataRow("\\b", "0,1,2,3")]
    [DataRow("\\B", "")]
    [DataRow("\\w", "0,2")]
    [DataRow("(?-u:\\w)", "0")]
    public void FindMatches_InvalidByteToo_IsNoWordCharacter(string pattern, string expected)
    {
        SearchedText text = SearchedText.Decode([(byte)'a', 0xFF, .. "\u0903"u8]);

        Assert.AreEqual(expected, string.Join(',', RipgrepMatcher.Build(new MatcherOptions { Patterns = [pattern] }).FindMatches(text).Select(match => match.Index)));
    }

    // Beside such a character a boundary is a look-around, which .NET's linear engine refuses.
    [TestMethod]
    public void FindMatches_BoundaryInAPatternThatBacktracksWithoutEnd_IsFinishedInLinearTime()
    {
        MatcherOptions options = new() { Patterns = ["\\b(a+)+$|(?<last>\u0903)"], LinearFallbackLimit = TimeSpan.FromMilliseconds(50) };
        RipgrepMatcher matcher = RipgrepMatcher.Build(options);
        string text = new string('a', 40) + "\u0903";

        Assert.AreEqual(new MatchSpan(40, 1), matcher.FindMatches(text).Single());
        Assert.AreEqual(new MatchSpan(40, 1), matcher.FindCaptures(text).Single().FindGroup("last"));
        Assert.IsTrue(matcher.SelectsLine(text));
    }

    private static string Find(MatcherOptions options, string text) =>
        string.Join('|', RipgrepMatcher.Build(options).FindMatches(text).Select(match => text.Substring(match.Index, match.Length)));
}
