using Snip.Fzf.Algorithm;
using Snip.Fzf.Options;

namespace Snip.Fzf.Query;

[TestClass]
public sealed class FzfQuerySettingsTests
{
    [TestMethod]
    [DataRow(new[] { FzfTiebreak.End, FzfTiebreak.Begin }, false)]
    [DataRow(new[] { FzfTiebreak.Length, FzfTiebreak.Begin, FzfTiebreak.End }, true)]
    [DataRow(new[] { FzfTiebreak.Length }, true)]
    [DataRow(new[] { FzfTiebreak.Pathname }, false)]
    [DataRow(new[] { FzfTiebreak.Pathname, FzfTiebreak.Begin }, false)]
    [DataRow(new[] { FzfTiebreak.Begin, FzfTiebreak.Pathname }, true)]
    [DataRow(new[] { FzfTiebreak.Chunk, FzfTiebreak.Pathname, FzfTiebreak.Index }, false)]
    public void From_MatchDirection_FollowsTheFirstBeginEndOrPathnameTiebreak(FzfTiebreak[] tiebreak, bool forward)
    {
        FzfOptions options = FzfOptions.Default with { Tiebreak = tiebreak, Exact = true, Literal = true, Scheme = FzfScheme.History };

        FzfQuerySettings settings = FzfQuerySettings.From(options);

        Assert.AreEqual(forward, settings.Forward);
        Assert.IsFalse(settings.Fuzzy);
        Assert.IsFalse(settings.Normalize);
        Assert.IsTrue(settings.WithPositions);
        Assert.AreEqual("history", settings.Scheme.Name);
    }

    [TestMethod]
    [DataRow(FzfAlgorithm.V1, FzfFuzzyAlgorithm.V1)]
    [DataRow(FzfAlgorithm.V2, FzfFuzzyAlgorithm.V2)]
    public void From_Algo_MapsToTheFuzzyAlgorithm(FzfAlgorithm algorithm, FzfFuzzyAlgorithm expected)
    {
        FzfOptions options = FzfOptions.Default with { Algorithm = algorithm };

        FzfQuerySettings settings = FzfQuerySettings.From(options);

        Assert.AreEqual(expected, settings.FuzzyAlgorithm);
    }

    [TestMethod]
    [DataRow(false, "--scheme=path")]
    [DataRow(true, "--scheme=default")]
    [DataRow(true, "--scheme=history")]
    [DataRow(true, "--scheme=path", "--tiebreak=length")]
    [DataRow(true, "--tac")]
    public void From_SchemeAndTiebreakArguments_GiveFzfsMatchDirection(bool forward, params string[] arguments)
    {
        FzfQuerySettings settings = FzfQuerySettings.From(Parse(arguments));

        Assert.AreEqual(forward, settings.Forward);
    }

    // Measured on the pinned fzf 0.76.0 (Windows, 2026-12-23), standard input from a file holding ab/ab and zz/ab:
    // fzf --scheme=path --filter=ab prints ab/ab, zz/ab, and so does --scheme=path --tiebreak=pathname. Both lines
    // score the same and are as long, so ab/ab stays first only when its match is the ab of the file name; matched
    // forward, it is the ab of the directory, before the last delimiter, which ranks last.
    [TestMethod]
    [DataRow("--scheme=path")]
    [DataRow("--scheme=path", "--tiebreak=pathname")]
    public void From_QueryInDirectoryAndFileName_RanksByTheFileNameAsFzf(params string[] arguments)
    {
        FzfQuery query = FzfQuery.Parse("ab", FzfQuerySettings.From(Parse(arguments)));

        FzfQueryMatch inBoth = query.Match("ab/ab")!;
        FzfQueryMatch inFileName = query.Match("zz/ab")!;

        Assert.AreEqual(inFileName.Score, inBoth.Score);
        Assert.AreEqual(new FzfQueryOffset(3, 5), inFileName.Offsets.Single());
        Assert.AreEqual(new FzfQueryOffset(3, 5), inBoth.Offsets.Single());
        CollectionAssert.AreEquivalent(new[] { 3, 4 }, inBoth.Positions!.ToArray());
    }

    private static FzfOptions Parse(string[] arguments) =>
        FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path)).Options!;
}
