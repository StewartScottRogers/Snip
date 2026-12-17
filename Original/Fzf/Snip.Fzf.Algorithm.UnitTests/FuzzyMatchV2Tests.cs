namespace Snip.Fzf.Algorithm;

[TestClass]
public sealed class FuzzyMatchV2Tests
{
    // Scores measured as rankings against fzf 0.76.0: `fzf -f fb --scheme=<scheme> --tiebreak=index` lists these lines in score order.
    [TestMethod]
    [DataRow("default", "FB", 62, 0, 1)]
    [DataRow("default", "a fb", 62, 2, 3)]
    [DataRow("default", "f b", 59, 0, 2)]
    [DataRow("default", "foo/bar", 56, 0, 4)]
    [DataRow("default", "foo_bar", 55, 0, 4)]
    [DataRow("default", "fooBar", 55, 0, 3)]
    [DataRow("default", "ŁódźFb", 53, 4, 5)]
    [DataRow("default", "f1b", 49, 0, 2)]
    [DataRow("default", "foobar", 48, 0, 3)]
    [DataRow("default", "fxxxxxb", 45, 0, 6)]
    [DataRow("default", "xf-b", 37, 1, 3)]
    [DataRow("default", "café_bar", 36, 2, 5)]
    [DataRow("default", "afxb", 29, 1, 3)]
    [DataRow("path", "FB", 59, 0, 1)]
    [DataRow("path", "a fb", 56, 2, 3)]
    [DataRow("path", "foo/bar", 54, 0, 4)]
    [DataRow("path", "foobar", 46, 0, 3)]
    [DataRow("history", "FB", 56, 0, 1)]
    [DataRow("history", "foo/bar", 51, 0, 4)]
    [DataRow("history", "ŁódźFb", 53, 4, 5)]
    public void Match_MeasuredInput_ReturnsFzfScoreAndPositions(string scheme, string text, int score, int first, int last)
    {
        MatchResult? result = Match(text, "fb", Settings(scheme));

        Assert.IsNotNull(result);
        Assert.AreEqual(score, result.Score);
        CollectionAssert.AreEqual(new[] { first, last }, result.Positions!.ToArray());
        Assert.AreEqual(first, result.Start);
        Assert.AreEqual(last + 1, result.End);
    }

    // fzf -f rs --scheme=path ranks src/sub/lib.rs first: both score alike and the path tiebreak decides.
    [TestMethod]
    public void Match_PathSchemeFileExtension_ScoresBothPathsAlike()
    {
        MatchSettings settings = Settings("path");

        MatchResult? main = Match("src/main.rs", "rs", settings);
        MatchResult? lib = Match("src/sub/lib.rs", "rs", settings);

        Assert.AreEqual(56, main!.Score);
        Assert.AreEqual(56, lib!.Score);
        CollectionAssert.AreEqual(new[] { 9, 10 }, main.Positions!.ToArray());
        CollectionAssert.AreEqual(new[] { 12, 13 }, lib.Positions!.ToArray());
    }

    [TestMethod]
    public void Match_NormalisedLatinText_MatchesAsciiQuery()
    {
        MatchResult? result = Match("café_bar", "cafe", Settings("default"));

        Assert.AreEqual(114, result!.Score);
        CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, result.Positions!.ToArray());
    }

    [TestMethod]
    public void Match_NormalisationOff_DoesNotMatchLatinText()
    {
        MatchResult? result = Match("café_bar", "cafe", Settings("default") with { Normalize = false });

        Assert.IsNull(result);
    }

    [TestMethod]
    public void Match_NonAsciiUpperCaseText_IsLoweredWhenCaseInsensitive()
    {
        MatchResult? result = Match("ŁÓdź", "łó", Settings("default") with { Normalize = false });

        CollectionAssert.AreEqual(new[] { 0, 1 }, result!.Positions!.ToArray());
    }

    [TestMethod]
    public void Match_CaseSensitive_DoesNotFoldText()
    {
        MatchSettings settings = Settings("default") with { CaseSensitive = true };

        Assert.IsNull(Match("FB", "fb", settings));
        Assert.IsNull(Match("ŁÓdź", "łó", settings));
        Assert.IsNotNull(Match("fooBar", "fB", settings));
    }

    [TestMethod]
    public void Match_WithoutPositions_StartsAtFirstOccurrenceOfFirstCharacter()
    {
        MatchResult? result = Match("xf fb", "fb", Settings("default") with { WithPositions = false });

        Assert.AreEqual(new MatchResult(1, 5, 62, null), result);
    }

    [TestMethod]
    public void Match_WithPositions_StartsAtBestPlacement()
    {
        MatchResult? result = Match("xf fb", "fb", Settings("default"));

        Assert.AreEqual(3, result!.Start);
        CollectionAssert.AreEqual(new[] { 3, 4 }, result.Positions!.ToArray());
    }

    [TestMethod]
    [DataRow(true, 0)]
    [DataRow(false, 3)]
    public void Match_TiedPlacements_ForwardTakesFirstBackwardTakesLast(bool forward, int start)
    {
        MatchResult? result = Match("fb fb", "fb", Settings("default") with { Forward = forward });

        Assert.AreEqual(62, result!.Score);
        Assert.AreEqual(start, result.Start);
    }

    [TestMethod]
    [DataRow(true, "abc b", 4)]
    [DataRow(true, "b b", 0)]
    [DataRow(false, "b b", 2)]
    [DataRow(false, "ab", 1)]
    public void Match_OneCharacterQuery_TakesBestBonus(bool forward, string text, int start)
    {
        MatchResult? result = Match(text, "b", Settings("default") with { Forward = forward });

        Assert.AreEqual(start, result!.Start);
        Assert.AreEqual(start + 1, result.End);
        CollectionAssert.AreEqual(new[] { start }, result.Positions!.ToArray());
    }

    [TestMethod]
    public void Match_OneCharacterQueryWithoutPositions_ReturnsNoPositions()
    {
        MatchResult? result = Match("abc", "b", Settings("default") with { WithPositions = false });

        Assert.AreEqual(new MatchResult(1, 2, 16, null), result);
    }

    [TestMethod]
    public void Match_BoundaryStartWithGap_BeatsContiguousRunInsideWord()
    {
        MatchResult? result = Match("axbxab", "ab", Settings("default"));

        CollectionAssert.AreEqual(new[] { 0, 2 }, result!.Positions!.ToArray());
    }

    [TestMethod]
    public void Match_BoundaryInsideRun_RestartsRunBonus()
    {
        MatchResult? result = Match("xa/b", "a/b", Settings("default"));

        Assert.AreEqual(65, result!.Score);
    }

    [TestMethod]
    public void Match_LongerQueryThanText_ReturnsNull()
    {
        Assert.IsNull(Match("ab", "abc", Settings("default")));
    }

    [TestMethod]
    public void Match_MissingCharacter_ReturnsNull()
    {
        Assert.IsNull(Match("fbx", "fz", Settings("default")));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Match_EmptyQuery_MatchesEmptySpan(bool withPositions)
    {
        MatchResult? result = Match("abc", string.Empty, Settings("default") with { WithPositions = withPositions });

        Assert.AreEqual((0, 0, 0), (result!.Start, result.End, result.Score));
        Assert.AreEqual(withPositions, result.Positions is not null);
    }

    [TestMethod]
    public void Match_CellsBeyondSlab_FallsBackToV1()
    {
        string text = new string('x', 60000) + "xaxbab";

        MatchResult? result = Match(text, "ab", Settings("default"));

        // v1 takes the first occurrence shrunk from its end (a at 60001, b at 60003); v2 would take the contiguous "ab".
        Assert.AreEqual(60001, result!.Start);
        Assert.AreEqual(60004, result.End);
    }

    [TestMethod]
    public void Match_LongQuery_ScoresEveryRow()
    {
        MatchResult? result = Match("a_b_c_d", "abcd", Settings("default"));

        CollectionAssert.AreEqual(new[] { 0, 2, 4, 6 }, result!.Positions!.ToArray());
        Assert.AreEqual(Match("a_b_c_d", "abcd", Settings("default") with { WithPositions = false })!.Score, result.Score);
    }

    [TestMethod]
    [DataRow("ab")]
    [DataRow("aab")]
    [DataRow("abb")]
    [DataRow("ba")]
    [DataRow("aba")]
    public void Match_EveryShortText_TracesOrderedPositionsOfTheQuery(string pattern)
    {
        MatchSettings settings = Settings("default");
        foreach (string text in ShortTexts("ab_B ", 6))
        {
            MatchResult? result = Match(text, pattern, settings);
            if (result is null)
            {
                continue;
            }

            IReadOnlyList<int> positions = result.Positions!;
            Assert.HasCount(pattern.Length, positions, text);
            Assert.AreEqual(result.Start, positions[0], text);
            Assert.AreEqual(result.End, positions[^1] + 1, text);
            for (int index = 0; index < positions.Count; index++)
            {
                Assert.AreEqual(pattern[index], char.ToLowerInvariant(text[positions[index]]), text);
                Assert.IsTrue(index == 0 || positions[index] > positions[index - 1], text);
            }
        }
    }

    private static IEnumerable<string> ShortTexts(string alphabet, int longest)
    {
        List<string> texts = [string.Empty];
        for (int length = 1; length <= longest; length++)
        {
            texts = [.. texts.SelectMany(prefix => alphabet.Select(character => prefix + character))];
            foreach (string text in texts)
            {
                yield return text;
            }
        }
    }

    private static MatchResult? Match(string text, string pattern, MatchSettings settings) =>
        FuzzyMatchV2.Match(GoUnicode.ToRunes(text), GoUnicode.ToRunes(pattern), settings);

    private static MatchSettings Settings(string scheme) =>
        new(ScoringScheme.FromName(scheme, '/')!, CaseSensitive: false, Normalize: true, Forward: true, WithPositions: true);
}
