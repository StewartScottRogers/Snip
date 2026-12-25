namespace Snip.Bat.Wildcards;

[TestClass]
public sealed class WildcardPatternTests
{
    [TestMethod]
    [DataRow("*", "", true)]
    [DataRow("*.txt", "a.TXT", true)]
    [DataRow("*.txt", ".hidden.txt", true)]
    [DataRow("*.txt", "a.txt.bak", false)]
    [DataRow("a*b*c", "aXbYbZc", true)]
    [DataRow("a*b*c", "aXbYbZ", false)]
    [DataRow("?.txt", "\U0001F600.txt", true)]
    [DataRow("?", "", false)]
    [DataRow("a", "ab", false)]
    [DataRow("é", "É", false)]
    [DataRow("[abc]", "B", true)]
    [DataRow("[abc]", "d", false)]
    [DataRow("[!abc]", "d", true)]
    [DataRow("[!abc]", "A", false)]
    [DataRow("[a-c]", "B", true)]
    [DataRow("[A-C]", "b", true)]
    [DataRow("[a-c]", "d", false)]
    [DataRow("[b-c]", "A", false)]
    [DataRow("[0-9]", "5", true)]
    [DataRow("[0-z]", "[", true)]
    [DataRow("[a-é]", "É", true)]
    [DataRow("[a-é]", "B", false)]
    [DataRow("[é-ü]", "a", false)]
    [DataRow("[0-9]", "a", false)]
    [DataRow("[é-ü]", "ê", true)]
    [DataRow("[a-]", "-", true)]
    [DataRow("[]a]", "]", true)]
    [DataRow("[!]a]", "]", false)]
    [DataRow("[[]x]", "[x]", true)]
    [DataRow("a]", "a]", true)]
    public void Matches_Name_FollowsGlob(string pattern, string name, bool expected) =>
        Assert.AreEqual(expected, WildcardPattern.Parse(pattern)!.Matches(name));

    [TestMethod]
    [DataRow("***")]
    [DataRow("a**")]
    [DataRow("**a")]
    [DataRow("a/**b")]
    [DataRow("[a")]
    [DataRow("[")]
    [DataRow("[]")]
    [DataRow("[!]")]
    public void Parse_InvalidPattern_IsNull(string pattern) => Assert.IsNull(WildcardPattern.Parse(pattern));

    [TestMethod]
    [DataRow("**", true, true)]
    [DataRow(@"a\**\b", true, true)]
    [DataRow("*", true, false)]
    [DataRow("a]", false, false)]
    public void Parse_Pattern_TellsWhatItHolds(string text, bool hasWildcards, bool isRecursive)
    {
        WildcardPattern pattern = WildcardPattern.Parse(text)!;

        Assert.AreEqual((text, hasWildcards, isRecursive), (pattern.Text, pattern.HasWildcards, pattern.IsRecursive));
    }

    [TestMethod]
    public void Matches_ManyStarsOnALongName_EndsAtOnce() =>
        Assert.IsFalse(WildcardPattern.Parse(string.Concat(Enumerable.Repeat("a*", 100)) + "b")!.Matches(new string('a', 5000)));
}
