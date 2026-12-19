namespace Snip.Gdu.Scanner.Filters.GoRegex;

[TestClass]
public sealed class GoRegexEscapeTests
{
    [TestMethod]
    [DataRow(@"\.", '.', 2)]
    [DataRow(@"\x41", 'A', 4)]
    [DataRow(@"\x{263a}z", 0x263A, 8)]
    [DataRow(@"\0", 0, 2)]
    [DataRow(@"\101", 'A', 4)]
    [DataRow(@"\1018", 'A', 4)]
    [DataRow(@"\t", '\t', 2)]
    [DataRow(@"\f", '\f', 2)]
    [DataRow(@"\r", '\r', 2)]
    [DataRow(@"\n", '\n', 2)]
    [DataRow(@"\xaF", 0xAF, 4)]
    public void Parse_Escape_GivesItsCodePoint(string text, int expected, int end)
    {
        int position = 0;

        int rune = GoRegexEscape.Parse(text, ref position);

        Assert.AreEqual((expected, end), (rune, position));
    }

    [TestMethod]
    public void NextRune_LoneSurrogate_ReadsAsReplacement()
    {
        Assert.AreEqual((0xFFFD, 1), GoRegexEscape.NextRune("\uD800a", 0));
    }

    [TestMethod]
    public void NextRune_PastTheEnd_ReadsNothing()
    {
        Assert.AreEqual((0xFFFD, 0), GoRegexEscape.NextRune("a", 1));
    }
}
