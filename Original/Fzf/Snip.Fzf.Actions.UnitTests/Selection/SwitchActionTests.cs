using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

// Measured with the pinned fzf 0.76.0 under script in WSL on 2026-12-18: --bind ctrl-x:toggle-sort over "ab b xb",
// "b", ctrl-x, Enter prints ab (b without it); --bind ctrl-x:disable-search, ctrl-x, "c", Enter prints a; "c", ctrl-a
// disable-search, ctrl-b enable-search, Enter prints c; --bind ctrl-x:hide-input, ctrl-x, "c", Enter prints a.
[TestClass]
public sealed class SwitchActionTests
{
    [TestMethod]
    public async Task ToggleSort_FlipsRankingAndSearchesAgain()
    {
        SelectionHarness harness = new("a|b|c");

        await harness.Run("toggle-sort");
        Assert.IsFalse(harness.Finder.IsSorted);

        await harness.Run("toggle-sort");
        Assert.IsTrue(harness.Finder.IsSorted);
        Assert.AreEqual(2, harness.Finder.Searches);
    }

    [TestMethod]
    public async Task DisableSearch_PausesWithoutSearching()
    {
        SelectionHarness harness = new("a|b|c");

        await harness.Run("disable-search");

        Assert.IsTrue(harness.Finder.IsSearchPaused);
        Assert.AreEqual(0, harness.Finder.Searches);
    }

    [TestMethod]
    public async Task EnableSearch_ResumesAndSearches()
    {
        SelectionHarness harness = new("a|b|c");
        harness.Finder.IsSearchPaused = true;

        await harness.Run("enable-search");

        Assert.IsFalse(harness.Finder.IsSearchPaused);
        Assert.AreEqual(1, harness.Finder.Searches);
    }

    [TestMethod]
    public async Task ToggleSearch_PausesWithoutSearching_ThenResumesAndSearches()
    {
        SelectionHarness harness = new("a|b|c");

        await harness.Run("toggle-search");
        Assert.IsTrue(harness.Finder.IsSearchPaused);
        Assert.AreEqual(0, harness.Finder.Searches);

        await harness.Run("toggle-search");
        Assert.IsFalse(harness.Finder.IsSearchPaused);
        Assert.AreEqual(1, harness.Finder.Searches);
    }

    [TestMethod]
    public async Task InputActions_HideAndShowTheInputSection()
    {
        SelectionHarness harness = new("a|b|c");

        await harness.Run("hide-input");
        Assert.IsTrue(harness.Finder.IsInputHidden);

        await harness.Run("show-input");
        Assert.IsFalse(harness.Finder.IsInputHidden);

        await harness.Run("toggle-input");
        Assert.IsTrue(harness.Finder.IsInputHidden);

        await harness.Run("toggle-input");
        Assert.IsFalse(harness.Finder.IsInputHidden);
    }

    [TestMethod]
    public async Task ToggleTrack_TurnsTrackOnAndOff()
    {
        SelectionHarness harness = new("a|b|c");

        await harness.Run("toggle-track");
        Assert.IsTrue(harness.Selection.Tracking.IsGlobal);

        await harness.Run("toggle-track");
        Assert.IsTrue(harness.Selection.Tracking.IsDisabled);
    }

    [TestMethod]
    public async Task ToggleTrackCurrent_FollowsTheCurrentItem_ThenStops()
    {
        SelectionHarness harness = new("a|b|c");
        harness.Selection.SetCursor(1);

        await harness.Run("toggle-track-current");
        Assert.AreEqual(FzfTracking.Current(1), harness.Selection.Tracking);

        await harness.Run("toggle-track-current");
        Assert.IsTrue(harness.Selection.Tracking.IsDisabled);
    }

    [TestMethod]
    [DataRow("track-current")]
    [DataRow("track")]
    public async Task TrackCurrent_FollowsTheCurrentItem_UntilUntrackCurrent(string name)
    {
        SelectionHarness harness = new("a|b|c");
        harness.Selection.SetCursor(2);

        await harness.Run(name);
        Assert.AreEqual(FzfTracking.Current(2), harness.Selection.Tracking);

        await harness.Run("untrack-current");
        Assert.IsTrue(harness.Selection.Tracking.IsDisabled);
    }
}
