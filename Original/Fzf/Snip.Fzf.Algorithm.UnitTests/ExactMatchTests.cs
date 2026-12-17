namespace Snip.Fzf.Algorithm;

[TestClass]
public sealed class ExactMatchTests
{
    // Scores measured as rankings against fzf 0.76.0: `fzf -f ba -e --tiebreak=index`.
    [TestMethod]
    [DataRow("a ba", 62, 2)]
    [DataRow("BA", 62, 0)]
    [DataRow("Cafe/ba", 59, 5)]
    [DataRow("foo_bar", 56, 4)]
    [DataRow("fooBar", 53, 3)]
    [DataRow("xbax", 36, 1)]
    public void Match_MeasuredInput_ReturnsFzfScore(string text, int score, int start)
    {
        MatchResult? result = Match(text, "ba", Settings(), boundaryCheck: false);

        Assert.AreEqual((start, start + 2, score), (result!.Start, result.End, result.Score));
        CollectionAssert.AreEqual(new[] { start, start + 1 }, result.Positions!.ToArray());
    }

    [TestMethod]
    public void Match_NoContiguousRun_ReturnsNull()
    {
        Assert.IsNull(Match("b-a", "ba", Settings(), boundaryCheck: false));
    }

    [TestMethod]
    public void Match_LaterBoundaryOccurrence_BeatsEarlierOne()
    {
        MatchResult? result = Match("xab ab", "ab", Settings(), boundaryCheck: false);

        Assert.AreEqual((4, 6, 62), (result!.Start, result.End, result.Score));
    }

    [TestMethod]
    public void Match_EqualNonBoundaryRuns_KeepsFirst()
    {
        MatchResult? result = Match("xabxab", "ab", Settings(), boundaryCheck: false);

        Assert.AreEqual((1, 3, 36), (result!.Start, result.End, result.Score));
    }

    [TestMethod]
    public void Match_PartialRun_RestartsAfterFirstCharacter()
    {
        MatchResult? result = Match("aaab", "aab", Settings(), boundaryCheck: false);

        Assert.AreEqual((1, 4, 56), (result!.Start, result.End, result.Score));
    }

    [TestMethod]
    [DataRow(true, 0)]
    [DataRow(false, 3)]
    public void Match_Direction_PicksOccurrenceNearestItsStart(bool forward, int start)
    {
        MatchResult? result = Match("ab ab", "ab", Settings() with { Forward = forward }, boundaryCheck: false);

        Assert.AreEqual((start, start + 2, 62), (result!.Start, result.End, result.Score));
    }

    [TestMethod]
    [DataRow("a foo_bar", "foo", true, 2, 95)]
    [DataRow("foo_bar", "bar", true, 4, 94)]
    [DataRow("foo bar", "foo", false, 0, 98)]
    [DataRow("foo bar", "bar", false, 4, 98)]
    [DataRow("_foo_", "foo", true, 1, 93)]
    public void MatchBoundary_WordOnBoundaries_ReturnsBoundaryScore(string text, string pattern, bool forward, int start, int score)
    {
        MatchResult? result = Match(text, pattern, Settings() with { Forward = forward }, boundaryCheck: true);

        Assert.AreEqual((start, start + pattern.Length, score), (result!.Start, result.End, result.Score));
    }

    [TestMethod]
    [DataRow("foo", "oo", true)]
    [DataRow("foox", "foo", true)]
    [DataRow("xfoo", "foo", false)]
    [DataRow("foo_x1", "x1x", true)]
    [DataRow("foo1", "foo", true)]
    public void MatchBoundary_WordInsideWord_ReturnsNull(string text, string pattern, bool forward)
    {
        Assert.IsNull(Match(text, pattern, Settings() with { Forward = forward }, boundaryCheck: true));
    }

    [TestMethod]
    public void Match_ShorterTextThanQuery_ReturnsNull()
    {
        Assert.IsNull(Match("a", "ab", Settings(), boundaryCheck: false));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Match_EmptyQuery_MatchesEmptySpan(bool withPositions)
    {
        MatchResult? result = Match("ab", string.Empty, Settings() with { WithPositions = withPositions }, boundaryCheck: false);

        Assert.AreEqual((0, 0, 0), (result!.Start, result.End, result.Score));
        Assert.AreEqual(withPositions, result.Positions is not null);
    }

    [TestMethod]
    public void Match_WithoutPositions_ReturnsNoPositions()
    {
        Assert.IsNull(Match("ab", "ab", Settings() with { WithPositions = false }, boundaryCheck: false)!.Positions);
    }

    private static MatchResult? Match(string text, string pattern, MatchSettings settings, bool boundaryCheck) =>
        ExactMatch.Match(GoUnicode.ToRunes(text), GoUnicode.ToRunes(pattern), settings, boundaryCheck);

    private static MatchSettings Settings() =>
        new(ScoringScheme.FromName("default", '/')!, CaseSensitive: false, Normalize: true, Forward: true, WithPositions: true);
}
