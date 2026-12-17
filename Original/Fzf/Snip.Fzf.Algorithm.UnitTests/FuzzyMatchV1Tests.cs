namespace Snip.Fzf.Algorithm;

[TestClass]
public sealed class FuzzyMatchV1Tests
{
    // Scores measured as rankings against fzf 0.76.0: `fzf -f ba --algo=v1 --tiebreak=index`.
    [TestMethod]
    [DataRow("a ba", 62, 2, 3)]
    [DataRow("Cafe/ba", 59, 5, 6)]
    [DataRow("b-a", 57, 0, 2)]
    [DataRow("foo_bar", 56, 4, 5)]
    [DataRow("café_bar", 56, 5, 6)]
    [DataRow("fooBar", 53, 3, 4)]
    [DataRow("xbax", 36, 1, 2)]
    public void Match_MeasuredInput_ReturnsFzfScoreAndPositions(string text, int score, int first, int last)
    {
        MatchResult? result = Match(text, "ba", Settings());

        Assert.AreEqual(score, result!.Score);
        CollectionAssert.AreEqual(new[] { first, last }, result.Positions!.ToArray());
    }

    [TestMethod]
    [DataRow("fxxxxxb", "fb", 45)]
    [DataRow("xa/b", "a/b", 65)]
    public void Match_GapsAndBoundaries_ScoreAsV2(string text, string pattern, int score)
    {
        MatchResult? result = Match(text, pattern, Settings());

        Assert.AreEqual(score, result!.Score);
    }

    [TestMethod]
    public void Match_FirstOccurrence_ShrinksFromEnd()
    {
        MatchResult? result = Match("axaxbab", "ab", Settings());

        Assert.AreEqual((2, 5), (result!.Start, result.End));
    }

    [TestMethod]
    public void Match_Backward_FindsLastOccurrence()
    {
        MatchResult? result = Match("ab ab", "ab", Settings() with { Forward = false });

        Assert.AreEqual((3, 5, 62), (result!.Start, result.End, result.Score));
    }

    [TestMethod]
    public void Match_WithoutPositions_ReturnsNoPositions()
    {
        MatchResult? result = Match("ab", "ab", Settings() with { WithPositions = false });

        Assert.IsNull(result!.Positions);
    }

    [TestMethod]
    public void Match_MissingCharacter_ReturnsNull()
    {
        Assert.IsNull(Match("ab", "ac", Settings()));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Match_EmptyQuery_MatchesEmptySpan(bool withPositions)
    {
        MatchResult? result = Match("ab", string.Empty, Settings() with { WithPositions = withPositions });

        Assert.AreEqual((0, 0, 0), (result!.Start, result.End, result.Score));
        Assert.AreEqual(withPositions, result.Positions is not null);
    }

    [TestMethod]
    public void IndexAt_Backward_CountsFromEnd()
    {
        Assert.AreEqual(3, FuzzyMatchV1.IndexAt(1, 5, forward: false));
        Assert.AreEqual(1, FuzzyMatchV1.IndexAt(1, 5, forward: true));
    }

    private static MatchResult? Match(string text, string pattern, MatchSettings settings) =>
        FuzzyMatchV1.Match(GoUnicode.ToRunes(text), GoUnicode.ToRunes(pattern), settings);

    private static MatchSettings Settings() =>
        new(ScoringScheme.FromName("default", '/')!, CaseSensitive: false, Normalize: true, Forward: true, WithPositions: true);
}
