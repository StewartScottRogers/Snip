namespace Snip.Fzf.Actions.Preview;

/// <summary>
/// The preview scroll actions on 100 lines in a window of 12. Each offset is one less than the first line number fzf
/// 0.76.0 showed for the same keys and layout (<c>seq 100</c>, tmux, 2026-12-21), except where a test says otherwise.
/// </summary>
[TestClass]
public sealed class FzfPreviewScrollActionTests
{
    [TestMethod]
    [DataRow("right", "preview-down preview-down", 2)]
    [DataRow("right", "preview-page-down", 12)]
    [DataRow("right", "preview-page-down preview-page-down preview-page-up", 12)]
    [DataRow("right", "preview-half-page-down", 6)]
    [DataRow("right", "preview-page-down preview-page-down preview-half-page-up", 18)]
    [DataRow("right", "preview-bottom", 88)]
    [DataRow("right", "preview-bottom preview-page-down", 99)]
    [DataRow("right", "preview-page-down preview-top", 0)]
    [DataRow("cycle", "preview-up", 99)]
    [DataRow("cycle", "preview-bottom preview-page-down", 0)]
    [DataRow("cycle,~2", "preview-page-down preview-top", 98)]
    [DataRow("~2", "preview-page-down preview-top", 2)]
    [DataRow("~2", "preview-page-down", 14)]
    [DataRow("~2", "preview-bottom", 88)]
    public async Task ExecuteAsync_LongText_MovesTheOffset(string layout, string actions, int expected)
    {
        PreviewHarness harness = PreviewHarness.Showing(100, "--preview-window=" + layout);

        // fzf draws the text with its header lines kept above, so its offset starts past them.
        harness.Preview.Text.Offset = (int)harness.Preview.ActiveLayout.HeaderLines;
        string calls = string.Empty;
        foreach (string action in actions.Split(' '))
        {
            calls = await harness.RunAsync(action);
        }

        Assert.AreEqual(expected, harness.Preview.Text.Offset);
        Assert.AreEqual("redraw", calls);
    }

    [TestMethod]
    public async Task ExecuteAsync_OddHeight_HalfAPageRoundsDown()
    {
        PreviewHarness harness = PreviewHarness.Showing(100);
        harness.Screen.Height = 13;
        harness.Preview.LayOutAgain();

        await harness.RunAsync("preview-half-page-down");

        Assert.AreEqual(6, harness.Preview.Text.Offset);
    }

    [TestMethod]
    public async Task ExecuteAsync_AtTheEndAlready_DrawsNothing()
    {
        PreviewHarness harness = PreviewHarness.Showing(100);

        Assert.AreEqual(string.Empty, await harness.RunAsync("preview-up"));
    }

    [TestMethod]
    public async Task ExecuteAsync_TextNotScrollable_StaysPut()
    {
        PreviewHarness harness = PreviewHarness.Showing(3);
        harness.Preview.Text.IsScrollable = false;

        Assert.AreEqual(string.Empty, await harness.RunAsync("preview-down"));
        Assert.AreEqual(0, harness.Preview.Text.Offset);
    }

    [TestMethod]
    public async Task ExecuteAsync_WindowHidden_StaysPut()
    {
        PreviewHarness harness = PreviewHarness.Showing(100, "--preview-window=hidden");

        Assert.AreEqual(string.Empty, await harness.RunAsync("preview-down"));
        harness.Preview.ScrollTo(5);
        Assert.AreEqual(0, harness.Preview.Text.Offset);
    }

    /// <summary>fzf 0.76.0 panics here with an integer divide by zero (measured: <c>seq 20</c>, <c>cycle,~20</c>).</summary>
    [TestMethod]
    public async Task ExecuteAsync_CycleWithOnlyHeaderLines_StaysAtTheHeader()
    {
        PreviewHarness harness = PreviewHarness.Showing(20, "--preview-window=cycle,~20");
        harness.Preview.Text.Offset = 20;

        Assert.AreEqual(string.Empty, await harness.RunAsync("preview-down"));
        Assert.AreEqual(20, harness.Preview.Text.Offset);
    }

    [TestMethod]
    public async Task ExecuteAsync_Following_PausesAwayFromTheEndAndResumesAtIt()
    {
        PreviewHarness harness = PreviewHarness.Showing(100, "--preview-window=follow");
        FzfPreviewText text = harness.Preview.Text;
        text.ResetFollowing(true);
        text.Offset = 88;

        await harness.RunAsync("preview-up");
        FzfPreviewFollowing away = text.Following;
        await harness.RunAsync("preview-down");

        Assert.AreEqual(FzfPreviewFollowing.Paused, away);
        Assert.AreEqual(FzfPreviewFollowing.On, text.Following);
    }

    [TestMethod]
    public async Task ExecuteAsync_NotFollowing_ScrollingToTheEndDoesNotStartIt()
    {
        PreviewHarness harness = PreviewHarness.Showing(100);

        await harness.RunAsync("preview-bottom");

        Assert.AreEqual(FzfPreviewFollowing.Off, harness.Preview.Text.Following);
    }
}
