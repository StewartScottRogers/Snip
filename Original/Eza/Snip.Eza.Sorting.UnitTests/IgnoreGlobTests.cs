namespace Snip.Eza.Sorting.UnitTests;

[TestClass]
public sealed class IgnoreGlobTests
{
    [TestMethod]
    [DataRow("*", ".dot", true)]
    [DataRow("*.txt", ".a.txt", true)]
    [DataRow("*.txt", "a.TXT", false)]
    [DataRow("?.txt", "9.txt", true)]
    [DataRow("?.txt", "10.txt", false)]
    [DataRow("[ab]*", "big.bin", true)]
    [DataRow("[ab]*", "c.Txt", false)]
    [DataRow("[!a]*", "a.txt", false)]
    [DataRow("[!a]*", "b.txt", true)]
    [DataRow("[^a]*", "a.txt", true)]
    [DataRow("[^a]*", "b.txt", false)]
    [DataRow("[a-c]x", "bx", true)]
    [DataRow("[a-c]x", "dx", false)]
    [DataRow("[a-]x", "-x", true)]
    [DataRow("[]]x", "]x", true)]
    [DataRow("[ab", "[ab", true)]
    [DataRow("[ab", "a", false)]
    [DataRow("{a,c}*", "a.txt", false)]
    [DataRow("{a,c}*", "{a,c}.txt", true)]
    [DataRow("a\\*", "a.txt", false)]
    [DataRow("a\\*", "a*", true)]
    [DataRow("a\\", "a\\", true)]
    [DataRow("*/src", "src", false)]
    [DataRow("a*b*c", "aXbYbZc", true)]
    [DataRow("a*b*c", "aXbYc", true)]
    [DataRow("a*b*c", "aXcYb", false)]
    [DataRow("a**", "a", true)]
    [DataRow("src", "src", true)]
    [DataRow("a[", "a[", true)]
    [DataRow("[!", "[!", true)]
    [DataRow("[!]", "[!]", true)]
    [DataRow("src", "src2", false)]
    public void IsMatch_MatchesAsEzaDoes(string pattern, string name, bool expected) =>
        Assert.AreEqual(expected, IgnoreGlob.Parse(pattern).IsMatch(name));

    [TestMethod]
    public void ParseList_SplitsAtPipesAndDropsEmptyPatterns()
    {
        IReadOnlyList<IgnoreGlob> globs = IgnoreGlob.ParseList("*.TXT||Zed|");

        Assert.AreEqual("*.TXT Zed", string.Join(" ", globs.Select(glob => glob.Pattern)));
    }
}
