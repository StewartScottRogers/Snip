namespace Snip.Globset;

[TestClass]
public sealed class GlobSetTests
{
    private static GlobSet CreateSet(params string[] patterns) => new(patterns.Select(pattern => Glob.Parse(pattern)));

    [TestMethod]
    public void MatchingIndexes_WithSeveralMatches_ListsThemInAscendingOrder()
    {
        GlobSet set = CreateSet("*.rs", "*.txt", "x*", "x.rs");

        IReadOnlyList<int> indexes = set.MatchingIndexes("x.rs");

        Assert.AreSequenceEqual(new[] { 0, 2, 3 }, indexes);
    }

    [TestMethod]
    public void MatchingIndexes_WithNoMatch_IsEmpty() => Assert.IsEmpty(CreateSet("*.rs").MatchingIndexes("x.txt"));

    [TestMethod]
    [DataRow("x.rs", true)]
    [DataRow("x.txt", true)]
    [DataRow("x.md", false)]
    public void IsMatch_WithTwoGlobs_IsTrueWhenEitherMatches(string path, bool expected) =>
        Assert.AreEqual(expected, CreateSet("*.rs", "*.txt").IsMatch(path));

    [TestMethod]
    public void IsMatch_WithGlobsOfDifferentOptions_KeepsEachOnesOwn()
    {
        GlobSet set = new([Glob.Parse("A"), Glob.Parse("B", new GlobOptions { CaseInsensitive = true })]);

        Assert.IsFalse(set.IsMatch("a"));
        Assert.IsTrue(set.IsMatch("b"));
    }

    [TestMethod]
    public void IsMatch_WithAnEmptySet_IsFalse()
    {
        GlobSet set = CreateSet();

        Assert.AreEqual(0, set.Count);
        Assert.IsFalse(set.IsMatch(""));
    }

    [TestMethod]
    public void EveryMember_WithNull_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new GlobSet(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => CreateSet().IsMatch(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => CreateSet().MatchingIndexes(null!));
    }
}
