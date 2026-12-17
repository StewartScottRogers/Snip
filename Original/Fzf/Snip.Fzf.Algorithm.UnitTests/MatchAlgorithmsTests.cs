namespace Snip.Fzf.Algorithm;

[TestClass]
public sealed class MatchAlgorithmsTests
{
    private static readonly MatchSettings Settings =
        new(ScoringScheme.FromName("default")!, CaseSensitive: false, Normalize: true, Forward: true, WithPositions: false);

    [TestMethod]
    public void FuzzyMatchV2_MatchingText_ReturnsScore()
    {
        Assert.AreEqual(new MatchResult(0, 2, 62, null), MatchAlgorithms.FuzzyMatchV2("FB", "fb", Settings));
    }

    [TestMethod]
    public void FuzzyMatchV1_MatchingText_ReturnsScore()
    {
        Assert.AreEqual(new MatchResult(0, 2, 62, null), MatchAlgorithms.FuzzyMatchV1("FB", "fb", Settings));
    }

    [TestMethod]
    public void ExactMatch_MatchingText_ReturnsScore()
    {
        Assert.AreEqual(new MatchResult(2, 4, 62, null), MatchAlgorithms.ExactMatch("a ba", "ba", Settings));
    }

    [TestMethod]
    public void ExactMatchBoundary_WordInsideWord_ReturnsNull()
    {
        Assert.IsNull(MatchAlgorithms.ExactMatchBoundary("xbax", "ba", Settings));
    }

    [TestMethod]
    public void PrefixMatch_MatchingText_ReturnsSpan()
    {
        Assert.AreEqual((0, 3), Span(MatchAlgorithms.PrefixMatch("src/main.rs", "src", Settings)));
    }

    [TestMethod]
    public void SuffixMatch_MatchingText_ReturnsSpan()
    {
        Assert.AreEqual((8, 11), Span(MatchAlgorithms.SuffixMatch("src/main.rs", ".rs", Settings)));
    }

    [TestMethod]
    public void EqualMatch_MatchingText_ReturnsSpan()
    {
        Assert.AreEqual((0, 7), Span(MatchAlgorithms.EqualMatch("Main.go", "main.go", Settings)));
    }

    private static (int Start, int End) Span(MatchResult? result) => (result!.Start, result.End);
}
