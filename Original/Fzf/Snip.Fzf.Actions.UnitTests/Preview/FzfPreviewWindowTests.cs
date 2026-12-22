using Snip.Fzf.Actions.Commands;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Actions.Preview;

/// <summary>
/// Showing, hiding, wrapping and running the preview. What each case shows and how often the command runs was measured
/// on fzf 0.76.0 under tmux (2026-12-21).
/// </summary>
[TestClass]
public sealed class FzfPreviewWindowTests
{
    private const string Hidden = "--preview-window=hidden";

    [TestMethod]
    public void LayOutAgain_FirstFrame_ShowsTheWindowAndRunsTheCommand()
    {
        PreviewHarness harness = new("--preview=echo {}");

        Assert.AreEqual("lay out|run echo 'a 1' at 0", harness.FirstCalls);
        Assert.AreEqual(12, harness.Preview.Height);
    }

    [TestMethod]
    public void LayOutAgain_AlreadyShown_DoesNotRunTheCommandAgain()
    {
        PreviewHarness harness = new("--preview=seq");
        harness.Screen.Height = 5;

        harness.Preview.LayOutAgain();

        Assert.AreEqual("lay out", harness.Screen.TakeCalls());
        Assert.AreEqual(5, harness.Preview.Height);
    }

    [TestMethod]
    public async Task TogglePreview_HiddenByDefault_ShowsItThenHidesIt()
    {
        PreviewHarness harness = new("--preview=seq", Hidden);
        Assert.AreEqual("lay out", harness.FirstCalls);
        Assert.IsFalse(harness.Preview.IsPreviewShown);

        Assert.AreEqual("lay out|run seq at 0", await harness.RunAsync("toggle-preview"));
        Assert.IsTrue(harness.Preview.IsPreviewShown);
        harness.Preview.Text.LineCount = 100;

        Assert.AreEqual("lay out|cancel", await harness.RunAsync("toggle-preview"));
        Assert.IsFalse(harness.Preview.IsPreviewShown);
        Assert.AreEqual(0, harness.Preview.Text.LineCount);
    }

    [TestMethod]
    public async Task ShowAndHidePreview_ActOnlyWhenTheyChangeSomething()
    {
        PreviewHarness harness = new("--preview=seq", Hidden);

        Assert.AreEqual(string.Empty, await harness.RunAsync("hide-preview"));
        Assert.AreEqual("lay out|run seq at 0", await harness.RunAsync("show-preview"));
        Assert.AreEqual(string.Empty, await harness.RunAsync("show-preview"));
        Assert.AreEqual("lay out|cancel", await harness.RunAsync("hide-preview"));
    }

    [TestMethod]
    public async Task ShowPreview_NothingMatches_ShowsTheWindowAndRunsNothing()
    {
        PreviewHarness harness = new("--preview=cat {f}", Hidden);
        harness.Finder.List();

        Assert.AreEqual("lay out", await harness.RunAsync("show-preview"));
        Assert.IsTrue(harness.Preview.IsPreviewShown);
        Assert.IsEmpty(harness.Finder.Files);
    }

    [TestMethod]
    [DataRow("toggle-preview")]
    [DataRow("show-preview")]
    [DataRow("hide-preview")]
    [DataRow("refresh-preview")]
    [DataRow("toggle-preview-wrap")]
    [DataRow("toggle-preview-wrap-word")]
    public async Task Action_WithoutAPreviewCommand_DoesNothing(string action)
    {
        PreviewHarness harness = new();

        Assert.AreEqual(string.Empty, await harness.RunAsync(action));
    }

    [TestMethod]
    public async Task Preview_WithoutAPreviewCommand_ShowsItsOutputUntilToggledAway()
    {
        PreviewHarness harness = new("--bind=x:preview(echo {1})");

        Assert.AreEqual("lay out|run echo 'a' at 0", await harness.PressAsync("x"));
        Assert.AreEqual("run echo 'a' at 0", await harness.PressAsync("x"));
        Assert.AreEqual("lay out|cancel", await harness.RunAsync("toggle-preview"));
        Assert.AreEqual(string.Empty, await harness.RunAsync("toggle-preview"));
    }

    [TestMethod]
    public async Task Preview_HiddenWindow_StaysShownForThePreviewCommand()
    {
        PreviewHarness harness = new("--preview=seq", Hidden);

        await harness.RunAsync("preview(echo one)");
        harness.Preview.Refresh();
        Assert.AreEqual("run seq at 0", harness.Screen.TakeCalls());

        harness.Preview.LayOutAgain();
        Assert.IsTrue(harness.Preview.IsPreviewShown);
        Assert.IsFalse(harness.Preview.ActiveLayout.Hidden);
    }

    [TestMethod]
    public async Task Preview_HiddenAlternative_IsShown()
    {
        PreviewHarness harness = new("--preview=seq", "--preview-window=right,<90(up,4)");
        await harness.RunAsync("toggle-preview");

        Assert.AreEqual("lay out|run echo one at 0", await harness.RunAsync("preview(echo one)"));
        Assert.AreEqual(FzfPreviewPosition.Up, harness.Preview.ActiveLayout.Position);
        Assert.IsFalse(harness.Preview.ActiveLayout.Hidden);
    }

    [TestMethod]
    public async Task Preview_SizeZeroAndHidden_StaysHidden()
    {
        PreviewHarness harness = new("--preview=seq", "--preview-window=0,hidden");

        Assert.AreEqual("lay out", await harness.RunAsync("preview(echo one)"));
        Assert.IsTrue(harness.Preview.ActiveLayout.Hidden);
    }

    [TestMethod]
    public async Task RefreshPreview_RunsTheCommandForTheStateNow()
    {
        PreviewHarness harness = new("--preview=echo {} {q}");
        harness.Finder.CurrentItem = harness.Finder.MatchedItems[1];
        harness.Finder.Query = "b";

        Assert.AreEqual("run echo 'b 2' 'b' at 0", await harness.RunAsync("refresh-preview"));
    }

    [TestMethod]
    public async Task RefreshPreview_NothingMatches_AsksForAnEmptyPreview()
    {
        PreviewHarness harness = new("--preview=echo {}");
        harness.Finder.List();

        Assert.AreEqual("run nothing", await harness.RunAsync("refresh-preview"));
    }

    [TestMethod]
    public async Task RefreshPreview_SizeZero_RunsTheCommandWithoutAWindowUntilHidden()
    {
        PreviewHarness harness = new("--preview=seq", "--preview-window=0,+40");

        Assert.AreEqual("run seq at 0", await harness.RunAsync("refresh-preview"));
        Assert.AreEqual("lay out|cancel", await harness.RunAsync("toggle-preview"));
        Assert.AreEqual(string.Empty, await harness.RunAsync("refresh-preview"));
    }

    [TestMethod]
    public async Task RefreshPreview_SizeZeroWithASizedAlternative_WaitsForAWindow()
    {
        PreviewHarness harness = new("--preview=seq", "--preview-window=0,<90(up,4)");

        Assert.AreEqual(string.Empty, await harness.RunAsync("refresh-preview"));
    }

    [TestMethod]
    public async Task ChangePreview_NewCommand_RunsInPlaceOfTheOldOne()
    {
        PreviewHarness harness = new("--preview=seq");

        Assert.AreEqual(string.Empty, await harness.RunAsync("change-preview(seq)"));
        Assert.AreEqual("lay out|run new 'a 1' at 0", await harness.RunAsync("change-preview(new {})"));
        Assert.AreEqual("new {}", harness.Preview.Command);
    }

    [TestMethod]
    public async Task ChangePreview_Empty_TakesTheWindowAwayUntilTheNextCommand()
    {
        PreviewHarness harness = new("--preview=seq");

        Assert.AreEqual("lay out", await harness.RunAsync("change-preview()"));
        Assert.IsFalse(harness.Preview.IsPreviewShown);
        Assert.AreEqual("lay out|run back at 0", await harness.RunAsync("change-preview(back)"));
    }

    [TestMethod]
    public async Task ChangePreview_HiddenWindow_StaysHidden()
    {
        PreviewHarness harness = new("--preview=seq", Hidden);

        Assert.AreEqual("lay out", await harness.RunAsync("change-preview(new)"));
        Assert.AreEqual("lay out|run new at 0", await harness.RunAsync("toggle-preview"));
    }

    [TestMethod]
    [DataRow("toggle-preview-wrap", true, false)]
    [DataRow("toggle-preview-wrap-word", true, true)]
    [DataRow("toggle-preview-wrap toggle-preview-wrap", false, false)]
    [DataRow("toggle-preview-wrap-word toggle-preview-wrap", false, false)]
    [DataRow("toggle-preview-wrap toggle-preview-wrap-word", true, true)]
    [DataRow("toggle-preview-wrap toggle-preview-wrap-word toggle-preview-wrap-word", false, false)]
    public async Task TogglePreviewWrap_EachOrder_LeavesFzfsWrapping(string actions, bool wrap, bool wrapWord)
    {
        PreviewHarness harness = new("--preview=seq");

        foreach (string action in actions.Split(' '))
        {
            Assert.AreEqual("redraw", await harness.RunAsync(action));
        }

        Assert.AreEqual((wrap, wrapWord), (harness.Preview.ActiveLayout.Wrap, harness.Preview.ActiveLayout.WrapWord));
    }

    [TestMethod]
    public async Task TogglePreviewWrapWord_WindowHidden_DoesNotCarryOver()
    {
        PreviewHarness harness = new("--preview=seq", Hidden);

        Assert.AreEqual(string.Empty, await harness.RunAsync("toggle-preview-wrap-word"));
        await harness.RunAsync("toggle-preview");

        Assert.IsFalse(harness.Preview.ActiveLayout.Wrap);
    }

    [TestMethod]
    public void HidePreview_ForClose_LeavesTheCommandRunning()
    {
        PreviewHarness harness = new("--preview=seq");

        harness.Preview.HidePreview();

        Assert.AreEqual("lay out", harness.Screen.TakeCalls());
        Assert.IsFalse(harness.Preview.IsPreviewShown);
    }

    [TestMethod]
    public void NullArguments_Throw()
    {
        FakeCommandFinder finder = new();
        FakePreviewScreen screen = new();
        FzfPlaceholderExpander expander = new(new(FzfShell.Choose(FzfPlatform.Unix, null, string.Empty), FzfPlaceholderDelimiter.Awk, false, "\n"), finder);
        FzfPreviewWindowSettings settings = new(string.Empty, FzfPreviewWindowSpec.Default(FzfBorderStyle.Rounded), FzfBorderStyle.Rounded);
        FzfPreviewWindow preview = new(settings, screen, screen, expander, finder);

        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfPreviewWindow(null!, screen, screen, expander, finder));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfPreviewWindow(settings, null!, screen, expander, finder));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfPreviewWindow(settings, screen, null!, expander, finder));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfPreviewWindow(settings, screen, screen, null!, finder));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfPreviewWindow(settings, screen, screen, expander, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => preview.ShowOnce(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => preview.ChangeCommand(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => preview.ChangeLayout(null!));
    }
}
