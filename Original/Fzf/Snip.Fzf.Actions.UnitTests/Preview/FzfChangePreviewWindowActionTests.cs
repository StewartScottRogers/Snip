using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;

namespace Snip.Fzf.Actions.Preview;

/// <summary><c>change-preview-window</c>: what each layout gives, and which layout a key applies next; measured on fzf 0.76.0 under tmux (2026-12-21).</summary>
[TestClass]
public sealed class FzfChangePreviewWindowActionTests
{
    private const string UpThenDown = "change-preview-window(up,4|down,4)";

    [TestMethod]
    [DataRow("x", FzfPreviewPosition.Up)]
    [DataRow("x x", FzfPreviewPosition.Down)]
    [DataRow("x x x", FzfPreviewPosition.Up)]
    [DataRow("x y", FzfPreviewPosition.Up, DisplayName = "the same text on another key has its own place")]
    [DataRow("x z", FzfPreviewPosition.Up, DisplayName = "so has each key of one binding")]
    [DataRow("x u r x", FzfPreviewPosition.Down, DisplayName = "unbind and rebind keep the place")]
    [DataRow("x t", FzfPreviewPosition.Down, DisplayName = "trigger shares the place")]
    public async Task ExecuteAsync_SeveralLayouts_AppliesTheNextOneOfThisBinding(string keys, FzfPreviewPosition expected)
    {
        PreviewHarness harness = new("--preview=seq", $"--bind=x,z:{UpThenDown}", $"--bind=y:{UpThenDown}", "--bind=u:unbind(x),r:rebind(x)", "--bind=t:trigger(x)");

        await harness.PressAsync(keys.Split(' '));

        Assert.AreEqual(expected, harness.Preview.ActiveLayout.Position);
    }

    [TestMethod]
    public async Task ExecuteAsync_HiddenThenEmpty_HidesTheWindowThenRunsTheCommandAgain()
    {
        PreviewHarness harness = new("--preview=seq", "--bind=x:change-preview-window(up,4|hidden|)");

        Assert.AreEqual("lay out|redraw", await harness.PressAsync("x"));
        Assert.AreEqual("lay out|cancel", await harness.PressAsync("x"));
        Assert.AreEqual("lay out|run seq at 0", await harness.PressAsync("x"));
        Assert.AreEqual(FzfPreviewPosition.Right, harness.Preview.ActiveLayout.Position);
    }

    [TestMethod]
    public async Task ExecuteAsync_StartedHidden_ALayoutShowsItAndAnEmptyOneHidesItAgain()
    {
        PreviewHarness harness = new("--preview=seq", "--preview-window=hidden", "--bind=x:change-preview-window(up,4|)");

        Assert.AreEqual("lay out|run seq at 0", await harness.PressAsync("x"));
        Assert.AreEqual("lay out|cancel", await harness.PressAsync("x"));
    }

    [TestMethod]
    [DataRow("up", true, true)]
    [DataRow("nowrap", false, false)]
    [DataRow("wrap", true, false)]
    [DataRow("default", false, false)]
    public async Task ExecuteAsync_WrappedByWord_CarriesTheWrappingOverUnlessTheLayoutSetsIt(string layout, bool wrap, bool wrapWord)
    {
        PreviewHarness harness = new("--preview=seq");
        await harness.RunAsync("toggle-preview-wrap-word");

        await harness.RunAsync($"change-preview-window({layout})");

        Assert.AreEqual((wrap, wrapWord), (harness.Preview.ActiveLayout.Wrap, harness.Preview.ActiveLayout.WrapWord));
    }

    [TestMethod]
    public async Task ExecuteAsync_NothingDiffers_DrawsNothing()
    {
        PreviewHarness harness = new("--preview=seq");

        Assert.AreEqual(string.Empty, await harness.RunAsync("change-preview-window(right)"));
    }

    [TestMethod]
    public async Task ExecuteAsync_Default_TakesTheBorderOfTheStyle()
    {
        PreviewHarness harness = new("--style=full:double", "--preview=seq", "--preview-window=border-none");

        await harness.RunAsync("change-preview-window(default)");

        Assert.AreEqual(FzfBorderStyle.Double, harness.Preview.ActiveLayout.Border);
    }

    [TestMethod]
    public async Task ExecuteAsync_NewScrollStart_ScrollsTheTextThereAndTheSameOneDoesNot()
    {
        PreviewHarness harness = PreviewHarness.Showing(61);

        Assert.AreEqual("redraw|redraw", await harness.RunAsync("change-preview-window(+30)"));
        Assert.AreEqual(29, harness.Preview.Text.Offset);

        await harness.RunAsync("preview-page-down");
        Assert.AreEqual(string.Empty, await harness.RunAsync("change-preview-window(+30)"));
        Assert.AreEqual(41, harness.Preview.Text.Offset);

        await harness.RunAsync("change-preview-window(default)");
        Assert.AreEqual(0, harness.Preview.Text.Offset);
    }

    [TestMethod]
    public async Task ExecuteAsync_Follow_StartsFollowingWithoutScrolling()
    {
        PreviewHarness harness = PreviewHarness.Showing(61);

        Assert.AreEqual(string.Empty, await harness.RunAsync("change-preview-window(follow)"));
        Assert.AreEqual(FzfPreviewFollowing.On, harness.Preview.Text.Following);
        Assert.AreEqual(0, harness.Preview.Text.Offset);

        await harness.RunAsync("change-preview-window(nofollow)");
        Assert.AreEqual(FzfPreviewFollowing.Off, harness.Preview.Text.Following);
    }

    [TestMethod]
    public async Task ExecuteAsync_WindowForcedByPreview_KeepsIt()
    {
        PreviewHarness harness = new("--bind=y:preview(echo one)");
        await harness.PressAsync("y");

        Assert.AreEqual("lay out|redraw", await harness.RunAsync("change-preview-window(up,4)"));
        Assert.IsTrue(harness.Preview.IsPreviewShown);
    }

    [TestMethod]
    public async Task ExecuteAsync_AlternativeHidden_StaysHidden()
    {
        PreviewHarness harness = new("--preview=seq", "--preview-window=right,<90(up,4)");
        await harness.RunAsync("toggle-preview");

        await harness.RunAsync("change-preview-window(cycle)");
        harness.Preview.LayOutAgain();

        Assert.IsFalse(harness.Preview.IsPreviewShown);
    }

    /// <summary>
    /// A new alternative that differs only in how its text is drawn is not looked at until the next layout, so the first
    /// <c>toggle-preview</c> hides the old one, which shows the new one and runs the command (measured).
    /// </summary>
    [TestMethod]
    public async Task ExecuteAsync_NewAlternativeSameWindow_TakesEffectAtTheNextLayout()
    {
        PreviewHarness harness = new("--preview=seq", "--preview-window=right,<90(up,4)");

        Assert.AreEqual("redraw", await harness.RunAsync("change-preview-window(<90(up,4,wrap))"));
        Assert.IsFalse(harness.Preview.ActiveLayout.Wrap);

        Assert.AreEqual("lay out|run seq at 0", await harness.RunAsync("toggle-preview"));
        Assert.IsTrue(harness.Preview.ActiveLayout.Wrap);
        Assert.AreEqual("lay out|cancel", await harness.RunAsync("toggle-preview"));
    }

    [TestMethod]
    public async Task ExecuteAsync_LowerThreshold_ReturnsToTheMainLayout()
    {
        PreviewHarness harness = new("--preview=seq", "--preview-window=right,<90(up,4)");

        Assert.AreEqual("lay out|redraw", await harness.RunAsync("change-preview-window(<30(up,4,wrap))"));
        Assert.AreEqual(FzfPreviewPosition.Right, harness.Preview.ActiveLayout.Position);
    }

    [TestMethod]
    public async Task ExecuteAsync_Default_DropsTheAlternative()
    {
        PreviewHarness harness = new("--preview=seq", "--preview-window=right,<90(up,4)");

        await harness.RunAsync("change-preview-window(default)");

        Assert.AreEqual(FzfPreviewWindowSpec.Default(FzfBorderStyles.UnixDefault), harness.Preview.ActiveLayout);
    }

    /// <summary>fzf 0.76.0 showed <c>40/100</c>, <c>2000000001/100</c> and <c>2147483648/100</c> for these (<c>seq 100</c>, tmux, 2026-12-21).</summary>
    [TestMethod]
    [DataRow("cycle,+2147483640", 39)]
    [DataRow("~2000000000,+5", 2000000000)]
    [DataRow("~2147483647,+5", 2147483647)]
    public async Task ExecuteAsync_ScrollNearTheLargestInt_StartsWhereFzfDoes(string layout, int expected)
    {
        PreviewHarness harness = PreviewHarness.Showing(100);

        await harness.RunAsync("change-preview-window(" + layout + ")");

        Assert.AreEqual(expected, harness.Preview.Text.Offset);
    }

    [TestMethod]
    public async Task ExecuteAsync_SeparatorComesOrGoes_LaysOutAgain()
    {
        PreviewHarness harness = new("--preview=seq");
        harness.Screen.Separator = layout => new FzfInfoSeparator(!layout.Cycle, 1);

        Assert.AreEqual("lay out|redraw", await harness.RunAsync("change-preview-window(cycle)"));
        Assert.IsTrue(harness.Preview.IsPreviewShown);
    }

    [TestMethod]
    public async Task ExecuteAsync_SeparatorOnlyChangesLength_RedrawsTheInfoLine()
    {
        PreviewHarness harness = new("--preview=seq");
        harness.Screen.Separator = layout => new FzfInfoSeparator(true, layout.Wrap ? 0 : 1);

        Assert.AreEqual("redraw|redraw info", await harness.RunAsync("change-preview-window(wrap)"));
    }
}
