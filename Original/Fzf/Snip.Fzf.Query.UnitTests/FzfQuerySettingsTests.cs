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
    public void From_MatchDirection_FollowsTheFirstBeginOrEndTiebreak(FzfTiebreak[] tiebreak, bool forward)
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
}
