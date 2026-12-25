using Snip.Fzf.Algorithm;
using Snip.Fzf.Options;

namespace Snip.Fzf.Query;

[TestClass]
public sealed class FzfQueryTests
{
    // The input of Fzf.md's Filter mode table, in its order.
    private static readonly string[] Candidates = ["src/main.rs", "src/sub/lib.rs", "docs/readme.md", "data.json", "Main.go"];

    private static readonly MatchSettings PositionSettings = new(ScoringScheme.FromName("default")!, false, true, true, true);

    [TestMethod]
    [DataRow("rs", FzfQueryTermKind.Fuzzy, false, "rs")]
    [DataRow("'rs", FzfQueryTermKind.Exact, false, "rs")]
    [DataRow("'main'", FzfQueryTermKind.ExactBoundary, false, "main")]
    [DataRow("^src", FzfQueryTermKind.Prefix, false, "src")]
    [DataRow(".rs$", FzfQueryTermKind.Suffix, false, ".rs")]
    [DataRow("^main$", FzfQueryTermKind.Equal, false, "main")]
    [DataRow("!rs", FzfQueryTermKind.Exact, true, "rs")]
    [DataRow("!'rs", FzfQueryTermKind.Fuzzy, true, "rs")]
    [DataRow("!^src", FzfQueryTermKind.Prefix, true, "src")]
    [DataRow("!.rs$", FzfQueryTermKind.Suffix, true, ".rs")]
    [DataRow("!'main'", FzfQueryTermKind.ExactBoundary, true, "main")]
    [DataRow("$", FzfQueryTermKind.Fuzzy, false, "$")]
    [DataRow("foo\\ bar", FzfQueryTermKind.Fuzzy, false, "foo bar")]
    [DataRow("  foo\\  ", FzfQueryTermKind.Fuzzy, false, "foo ")]
    public void Parse_ExtendedTerm_ReturnsFzfTermKind(string query, FzfQueryTermKind kind, bool inverse, string text)
    {
        FzfQuery parsed = FzfQuery.Parse(query, new FzfQuerySettings());

        FzfQueryTerm term = parsed.TermSets.Single().Single();
        Assert.AreEqual((kind, inverse, text), (term.Kind, term.Inverse, term.Text));
    }

    [TestMethod]
    [DataRow("'")]
    [DataRow("!")]
    [DataRow("^")]
    [DataRow("   ")]
    [DataRow("")]
    public void Parse_OperatorOnly_HasNoTerm(string query)
    {
        Assert.IsTrue(FzfQuery.Parse(query, new FzfQuerySettings()).IsEmpty);
    }

    [TestMethod]
    public void Parse_BarBetweenTerms_JoinsThemInOneSet()
    {
        FzfQuery parsed = FzfQuery.Parse("rs | go  !src", new FzfQuerySettings());

        Assert.HasCount(2, parsed.TermSets);
        CollectionAssert.AreEqual(new[] { "rs", "go" }, parsed.TermSets[0].Select(term => term.Text).ToArray());
        Assert.IsTrue(parsed.TermSets[1].Single().Inverse);
    }

    [TestMethod]
    public void Parse_LeadingBar_IsAFuzzyTerm()
    {
        FzfQuery parsed = FzfQuery.Parse("| rs", new FzfQuerySettings());

        CollectionAssert.AreEqual(new[] { "|", "rs" }, parsed.TermSets.Select(set => set.Single().Text).ToArray());
    }

    [TestMethod]
    public void Parse_TrailingBar_IsDropped()
    {
        Assert.AreEqual("rs", FzfQuery.Parse("rs |", new FzfQuerySettings()).TermSets.Single().Single().Text);
    }

    [TestMethod]
    public void Parse_BarAfterBar_IsATermInTheSameSet()
    {
        FzfQuery parsed = FzfQuery.Parse("a | | b", new FzfQuerySettings());

        CollectionAssert.AreEqual(new[] { "a", "|" }, parsed.TermSets[0].Select(term => term.Text).ToArray());
        Assert.AreEqual("b", parsed.TermSets[1].Single().Text);
    }

    [TestMethod]
    [DataRow("mn", FzfQueryTermKind.Exact)]
    [DataRow("'mn", FzfQueryTermKind.Fuzzy)]
    public void Parse_ExactMode_FlipsFuzzyAndExact(string query, FzfQueryTermKind kind)
    {
        Assert.AreEqual(kind, FzfQuery.Parse(query, new FzfQuerySettings { Fuzzy = false }).TermSets.Single().Single().Kind);
    }

    [TestMethod]
    [DataRow(true, FzfQueryTermKind.Fuzzy)]
    [DataRow(false, FzfQueryTermKind.Exact)]
    public void Parse_NoExtended_IsOneTerm(bool fuzzy, FzfQueryTermKind kind)
    {
        FzfQuery parsed = FzfQuery.Parse(" 'foo | Bar ", new FzfQuerySettings { Extended = false, Fuzzy = fuzzy });

        FzfQueryTerm term = parsed.TermSets.Single().Single();
        Assert.AreEqual((kind, false, " 'foo | Bar ", true), (term.Kind, term.Inverse, term.Text, term.CaseSensitive));
    }

    [TestMethod]
    public void Parse_NoExtendedEmpty_IsEmpty()
    {
        Assert.IsTrue(FzfQuery.Parse(string.Empty, new FzfQuerySettings { Extended = false }).IsEmpty);
    }

    [TestMethod]
    [DataRow("main", FzfCaseMode.Smart, new[] { "src/main.rs", "Main.go" })]
    [DataRow("Main", FzfCaseMode.Smart, new[] { "Main.go" })]
    [DataRow("MAIN", FzfCaseMode.Ignore, new[] { "src/main.rs", "Main.go" })]
    [DataRow("main", FzfCaseMode.Respect, new[] { "src/main.rs" })]
    public void Match_CaseMode_MatchesAsMeasured(string query, FzfCaseMode caseMode, string[] expected)
    {
        CollectionAssert.AreEqual(expected, Matching(query, new FzfQuerySettings { CaseMode = caseMode }));
    }

    [TestMethod]
    [DataRow("mn", true, new[] { "src/main.rs", "Main.go" })]
    [DataRow("mn", false, new string[0])]
    [DataRow("zzz", true, new string[0])]
    [DataRow("'rs", true, new[] { "src/main.rs", "src/sub/lib.rs" })]
    [DataRow("^src", true, new[] { "src/main.rs", "src/sub/lib.rs" })]
    [DataRow(".rs$", true, new[] { "src/main.rs", "src/sub/lib.rs" })]
    [DataRow("!rs", true, new[] { "docs/readme.md", "data.json", "Main.go" })]
    [DataRow("json | md", true, new[] { "docs/readme.md", "data.json" })]
    [DataRow("(", true, new string[0])]
    [DataRow("rs | go !src", true, new[] { "Main.go" })]
    [DataRow("ma json | go", true, new[] { "Main.go" })]
    [DataRow("'main'", true, new[] { "src/main.rs", "Main.go" })]
    [DataRow("^data.json$", true, new[] { "data.json" })]
    public void Match_FilterModeTable_MatchesAsMeasured(string query, bool fuzzy, string[] expected)
    {
        CollectionAssert.AreEqual(expected, Matching(query, new FzfQuerySettings { Fuzzy = fuzzy }));
    }

    [TestMethod]
    public void Match_NoExtended_KeepsTheSpaceInTheTerm()
    {
        FzfQuerySettings settings = new() { Extended = false };

        Assert.IsNull(FzfQuery.Parse("ma rs", settings).Match("src/main.rs"));
        Assert.IsNotNull(FzfQuery.Parse("o b", settings).Match("foo bar"));
    }

    [TestMethod]
    public void Match_TwoTermSets_SumsScoresAndJoinsPositions()
    {
        FzfQuery query = FzfQuery.Parse("src 'rs", new FzfQuerySettings { WithPositions = true });
        MatchResult first = MatchAlgorithms.FuzzyMatchV2("src/main.rs", "src", PositionSettings)!;
        MatchResult second = MatchAlgorithms.ExactMatch("src/main.rs", "rs", PositionSettings)!;

        FzfQueryMatch match = query.Match("src/main.rs")!;

        Assert.AreEqual(first.Score + second.Score, match.Score);
        CollectionAssert.AreEqual(new[] { new FzfQueryOffset(first.Start, first.End), new FzfQueryOffset(9, 11) }, match.Offsets.ToArray());
        CollectionAssert.AreEqual(first.Positions!.Concat([9, 10]).ToArray(), match.Positions!.ToArray());
    }

    [TestMethod]
    public void Match_InverseTermNotFound_AddsZeroOffsetAndScore()
    {
        FzfQueryMatch match = FzfQuery.Parse("!rs", new FzfQuerySettings { WithPositions = true }).Match("data.json")!;

        Assert.AreEqual(0, match.Score);
        Assert.AreEqual(new FzfQueryOffset(0, 0), match.Offsets.Single());
        Assert.IsEmpty(match.Positions!);
    }

    [TestMethod]
    public void Match_InverseThenPositiveInOneSet_PositiveTermDecides()
    {
        FzfQueryMatch match = FzfQuery.Parse("!zz | json", new FzfQuerySettings()).Match("data.json")!;

        Assert.AreEqual(new FzfQueryOffset(5, 9), match.Offsets.Single());
        Assert.IsGreaterThan(0, match.Score);
        Assert.IsNull(match.Positions);
    }

    [TestMethod]
    public void Match_EmptyQuery_MatchesWithScoreZero()
    {
        FzfQueryMatch match = FzfQuery.Parse(string.Empty, new FzfQuerySettings()).Match("anything")!;

        Assert.AreEqual((0, 0), (match.Score, match.Offsets.Count));
    }

    [TestMethod]
    public void Match_FuzzyV1_UsesTheV1Algorithm()
    {
        FzfQuerySettings settings = new() { FuzzyAlgorithm = FzfFuzzyAlgorithm.V1, Forward = false };
        MatchSettings matchSettings = new(settings.Scheme, false, true, false, false);

        FzfQueryMatch match = FzfQuery.Parse("ab", settings).Match("a_b_ab")!;

        Assert.AreEqual(MatchAlgorithms.FuzzyMatchV1("a_b_ab", "ab", matchSettings)!.Score, match.Score);
    }

    [TestMethod]
    public void Match_DecomposedCandidate_MatchesThroughTheAlternative()
    {
        FzfQuery query = FzfQuery.Parse("'café", new FzfQuerySettings());

        Assert.AreEqual("cafe\u0301", query.TermSets.Single().Single().Alternative);
        Assert.IsNotNull(query.Match("le cafe\u0301"));
        Assert.IsNull(query.Match("le cafe"));
    }

    [TestMethod]
    public void Match_NoExtendedDecomposedCandidate_MatchesThroughTheAlternative()
    {
        Assert.IsNotNull(FzfQuery.Parse("café", new FzfQuerySettings { Extended = false }).Match("cafe\u0301"));
    }

    // Each row is measured on fzf 0.76.0.
    [TestMethod]
    [DataRow("\u00e9", new[] { "e\u0301", "\u00e9", "e" }, new[] { "e\u0301", "\u00e9" })]
    [DataRow("^\u00e9", new[] { "e\u0301", "\u00e9", "e" }, new[] { "e\u0301", "\u00e9" })]
    [DataRow("\u00e9$", new[] { "e\u0301", "\u00e9", "e" }, new[] { "e\u0301", "\u00e9" })]
    [DataRow("'\u00e9", new[] { "e\u0301", "\u00e9", "e" }, new[] { "e\u0301", "\u00e9" })]
    [DataRow("\u00f1", new[] { "n\u0303", "e\u0301", "e\u0300", "x", "\u00f1", "\u00e9" }, new[] { "n\u0303", "\u00f1" })]
    [DataRow("\u00e8", new[] { "e\u0300", "e\u0301", "\u00e9" }, new[] { "e\u0300" })]
    [DataRow("!\u00e9", new[] { "e\u0301", "e", "\u00e9" }, new[] { "e" })]
    [DataRow("e\u0301", new[] { "e\u0301", "e", "\u00e9" }, new[] { "e\u0301", "\u00e9" })]
    [DataRow("\uac00", new[] { "\u1100\u1161", "\uac00" }, new[] { "\u1100\u1161", "\uac00" })]
    public void Match_BothSpellingsOfALetter_MatchesAsMeasured(string query, string[] candidates, string[] expected)
    {
        FzfQuery parsed = FzfQuery.Parse(query, new FzfQuerySettings());

        CollectionAssert.AreEqual(expected, candidates.Where(candidate => parsed.Match(candidate) is not null).ToArray());
    }

    [TestMethod]
    [DataRow("\u00e9", "\u00e9")]
    [DataRow("e\u0301", "e\u0301")]
    public void Match_LiteralAccentedLetter_MatchesOnlyItsOwnSpelling(string query, string expected)
    {
        FzfQuery parsed = FzfQuery.Parse(query, new FzfQuerySettings { Normalize = false });

        CollectionAssert.AreEqual(new[] { expected }, new[] { "e\u0301", "e", "\u00e9" }.Where(candidate => parsed.Match(candidate) is not null).ToArray());
    }

    [TestMethod]
    [DataRow("e\u0301\u0323b", new[] { 0, 1 }, DisplayName = "Another mark follows")]
    [DataRow("\u0301 e\u0301", new[] { 2, 3 }, DisplayName = "A mark starts the line")]
    [DataRow("e e\u0301", new[] { 2, 3 }, DisplayName = "A plain letter comes first")]
    [DataRow("e\u0301 \u00e9", new[] { 3 }, DisplayName = "The composed letter wins wherever it is")]
    public void Match_AccentedLetter_PositionsHoldTheLetterAndItsMark(string candidate, int[] expected)
    {
        FzfQueryMatch match = FzfQuery.Parse("'\u00e9", new FzfQuerySettings { WithPositions = true }).Match(candidate)!;

        CollectionAssert.AreEqual(expected, match.Positions!.ToArray());
        Assert.AreEqual(new FzfQueryOffset(expected[0], expected[^1] + 1), match.Offsets.Single());
    }

    [TestMethod]
    public void Parse_LiteralOrMixedForms_HasNoAlternative()
    {
        Assert.IsNull(FzfQuery.Parse("café", new FzfQuerySettings { Normalize = false }).TermSets.Single().Single().Alternative);
        Assert.IsNull(FzfQuery.Parse("é e\u0301", new FzfQuerySettings()).TermSets[0].Single().Alternative);
    }

    [TestMethod]
    public void Parse_AccentedTerm_IsNotNormalized()
    {
        FzfQuery parsed = FzfQuery.Parse("cafe café", new FzfQuerySettings());

        CollectionAssert.AreEqual(new[] { true, false }, parsed.TermSets.Select(set => set.Single().Normalize).ToArray());
    }

    [TestMethod]
    public void Match_NthWithDelimiter_MatchesOnlyThatField()
    {
        FzfQuerySettings settings = new() { Nth = [new FzfFieldRange(2, 2)], Delimiter = FzfFieldDelimiter.FromOption("/"), WithPositions = true };

        CollectionAssert.AreEqual(new[] { "src/main.rs", "docs/readme.md" }, Matching("m", settings));
        CollectionAssert.AreEqual(new[] { 4 }, FzfQuery.Parse("m", settings).Match("src/main.rs")!.Positions!.ToArray());
    }

    [TestMethod]
    public void Match_NthAwkStyle_OffsetsByTheFieldsBefore()
    {
        FzfQuerySettings settings = new() { Nth = [new FzfFieldRange(-1, -1)], WithPositions = true };
        FzfQuery query = FzfQuery.Parse("m", settings);

        Assert.IsNull(query.Match("m x"));
        Assert.AreEqual(new FzfQueryOffset(3, 4), query.Match(" x m")!.Offsets.Single());
    }

    [TestMethod]
    public void Match_NthWithRegexDelimiter_StripsTheLastDelimiter()
    {
        FzfQuerySettings settings = new() { Nth = [new FzfFieldRange(2, 2)], Delimiter = FzfFieldDelimiter.FromOption("[0-9]+") };
        FzfQuery query = FzfQuery.Parse("m$", settings);

        Assert.IsNull(query.Match("a1b2c"));
        Assert.IsNotNull(query.Match("a1m2c"));
        Assert.IsNotNull(query.Match("x99m"));
    }

    [TestMethod]
    public void ParseAndMatch_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfQuery.Parse(null!, new FzfQuerySettings()));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfQuery.Parse("a", null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfQuery.Parse("a", new FzfQuerySettings()).Match(null!));
    }

    private static string[] Matching(string query, FzfQuerySettings settings)
    {
        FzfQuery parsed = FzfQuery.Parse(query, settings);
        return [.. Candidates.Where(candidate => parsed.Match(candidate) is not null)];
    }
}
