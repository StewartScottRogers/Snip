using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf;

[TestClass]
public sealed class FzfFilterModeTests
{
    [TestMethod]
    [DataRow(new[] { FzfTiebreak.End, FzfTiebreak.Begin }, false)]
    [DataRow(new[] { FzfTiebreak.Length, FzfTiebreak.Begin, FzfTiebreak.End }, true)]
    [DataRow(new[] { FzfTiebreak.Length }, true)]
    public void QuerySettings_MatchDirection_FollowsTheFirstBeginOrEndTiebreak(FzfTiebreak[] tiebreak, bool forward)
    {
        FzfOptions options = FzfOptions.Default with { Tiebreak = tiebreak, Exact = true, Literal = true, Scheme = FzfScheme.History };

        FzfQuerySettings settings = FzfFilterMode.QuerySettings(options, FzfFieldDelimiter.Awk);

        Assert.AreEqual(forward, settings.Forward);
        Assert.IsFalse(settings.Fuzzy);
        Assert.IsFalse(settings.Normalize);
        Assert.IsTrue(settings.WithPositions);
        Assert.AreEqual("history", settings.Scheme.Name);
    }
}
