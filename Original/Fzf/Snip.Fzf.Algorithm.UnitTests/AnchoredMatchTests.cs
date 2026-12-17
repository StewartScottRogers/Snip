namespace Snip.Fzf.Algorithm;

[TestClass]
public sealed class AnchoredMatchTests
{
    [TestMethod]
    public void Prefix_LeadingWhitespace_IsSkipped()
    {
        MatchResult? result = AnchoredMatch.Prefix(Runes("  Foobar"), Runes("foo"), Settings());

        Assert.AreEqual((2, 5, 88), (result!.Start, result.End, result.Score));
        CollectionAssert.AreEqual(new[] { 2, 3, 4 }, result.Positions!.ToArray());
    }

    [TestMethod]
    public void Prefix_QueryStartingWithSpace_KeepsLeadingWhitespace()
    {
        Assert.IsNotNull(AnchoredMatch.Prefix(Runes(" foo"), Runes(" f"), Settings()));
        Assert.IsNull(AnchoredMatch.Prefix(Runes("foo"), Runes(" f"), Settings()));
    }

    [TestMethod]
    [DataRow("barfoo")]
    [DataRow("  f")]
    public void Prefix_NotAtStart_ReturnsNull(string text)
    {
        Assert.IsNull(AnchoredMatch.Prefix(Runes(text), Runes("foo"), Settings()));
    }

    [TestMethod]
    public void Prefix_EmptyQuery_MatchesEmptySpan()
    {
        Assert.AreEqual(new MatchResult(0, 0, 0, null), AnchoredMatch.Prefix(Runes("ab"), [], Settings() with { WithPositions = false }));
    }

    [TestMethod]
    public void Suffix_TrailingWhitespace_IsSkipped()
    {
        MatchResult? result = AnchoredMatch.Suffix(Runes("fooBAR  "), Runes("bar"), Settings());

        Assert.AreEqual((3, 6, 76), (result!.Start, result.End, result.Score));
    }

    [TestMethod]
    public void Suffix_QueryEndingWithSpace_KeepsTrailingWhitespace()
    {
        MatchResult? result = AnchoredMatch.Suffix(Runes("ab "), Runes("ab "), Settings());

        Assert.AreEqual((0, 3, 88), (result!.Start, result.End, result.Score));
    }

    [TestMethod]
    [DataRow("foobaz")]
    [DataRow("r")]
    public void Suffix_NotAtEnd_ReturnsNull(string text)
    {
        Assert.IsNull(AnchoredMatch.Suffix(Runes(text), Runes("bar"), Settings()));
    }

    [TestMethod]
    public void Suffix_EmptyQuery_MatchesEmptySpanBeforeTrailingWhitespace()
    {
        Assert.AreEqual(new MatchResult(2, 2, 0, null), AnchoredMatch.Suffix(Runes("ab  "), [], Settings() with { WithPositions = false }));
    }

    [TestMethod]
    public void Suffix_CaseSensitive_DoesNotFoldText()
    {
        Assert.IsNull(AnchoredMatch.Suffix(Runes("fooBAR"), Runes("bar"), Settings() with { CaseSensitive = true }));
    }

    [TestMethod]
    public void Equal_SurroundingWhitespace_IsTrimmed()
    {
        MatchResult? result = AnchoredMatch.Equal(Runes(" Foo "), Runes("foo"), Settings());

        Assert.AreEqual((1, 4, 88), (result!.Start, result.End, result.Score));
    }

    [TestMethod]
    public void Equal_QueryWithSpaces_KeepsWhitespace()
    {
        MatchResult? result = AnchoredMatch.Equal(Runes(" Foo "), Runes(" foo "), Settings());

        Assert.AreEqual((0, 5, 140), (result!.Start, result.End, result.Score));
    }

    [TestMethod]
    [DataRow("Café", "cafe", true)]
    [DataRow("cafe", "café", true)]
    [DataRow("Café", "cafe", false)]
    public void Equal_Normalisation_FoldsTextAndQuery(string text, string pattern, bool normalize)
    {
        MatchResult? result = AnchoredMatch.Equal(Runes(text), Runes(pattern), Settings() with { Normalize = normalize });

        Assert.AreEqual(normalize, result is not null);
    }

    [TestMethod]
    [DataRow("food")]
    [DataRow("fox")]
    [DataRow("")]
    public void Equal_DifferentText_ReturnsNull(string text)
    {
        Assert.IsNull(AnchoredMatch.Equal(Runes(text), Runes("foo"), Settings()));
    }

    [TestMethod]
    public void Equal_CaseSensitive_DoesNotFoldText()
    {
        Assert.IsNull(AnchoredMatch.Equal(Runes("Foo"), Runes("foo"), Settings() with { CaseSensitive = true }));
        Assert.IsNotNull(AnchoredMatch.Equal(Runes("foo"), Runes("foo"), Settings() with { CaseSensitive = true }));
    }

    [TestMethod]
    public void Equal_EmptyQuery_ReturnsNull()
    {
        Assert.IsNull(AnchoredMatch.Equal(Runes("foo"), [], Settings()));
    }

    private static int[] Runes(string text) => GoUnicode.ToRunes(text);

    private static MatchSettings Settings() =>
        new(ScoringScheme.FromName("default", '/')!, CaseSensitive: false, Normalize: true, Forward: true, WithPositions: true);
}
