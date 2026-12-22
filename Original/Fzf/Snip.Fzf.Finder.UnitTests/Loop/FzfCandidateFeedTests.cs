using Snip.Fzf.Filter;
using Snip.Fzf.Options;

namespace Snip.Fzf.Finder.Loop;

[TestClass]
public sealed class FzfCandidateFeedTests
{
    [TestMethod]
    public async Task SwitchTo_ASourceThatKeepsSending_RefreshesTenMillisecondsLaterEachTimeUpTo100()
    {
        ManualClock clock = new();
        FzfFinderWork work = new();
        FzfCandidates candidates = new(FzfFilterSettings.From(FzfOptions.Default));
        using FzfCandidateFeed feed = new(candidates, work, clock, _ => ValueTask.CompletedTask);
        ScriptedCandidates source = new ScriptedCandidates().Send("first");
        feed.SwitchTo(source);
        await work.RunWaitingAsync(() => false, CancellationToken.None);
        Assert.AreEqual(1, candidates.Count);

        for (int refresh = 1; refresh <= 12; refresh++)
        {
            source.Send("next");
            await work.RunWaitingAsync(() => false, CancellationToken.None);
            Assert.AreEqual(refresh, candidates.Count);

            await clock.ElapseAsync(TimeSpan.FromMilliseconds(Math.Min(10 * refresh, 100)));
            await work.RunWaitingAsync(() => false, CancellationToken.None);
            Assert.AreEqual(refresh + 1, candidates.Count);
        }
    }
}
