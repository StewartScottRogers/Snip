using Snip.Fzf.Actions.Mouse;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Actions.Preview;

/// <summary><see cref="FzfPreviewWindow"/> as the mouse drags it, translated from the preview dragging of fzf 0.76.0's <c>actMouse</c>.</summary>
[TestClass]
public sealed class FzfPreviewWindowMouseTests
{
    [TestMethod]
    public void ScrollBy_KeepsInsideTheText()
    {
        PreviewHarness harness = PreviewHarness.Showing(100);
        IFzfMousePreview mouse = harness.Preview;

        mouse.ScrollBy(3);
        int down = mouse.Offset;
        mouse.ScrollBy(-9);

        Assert.AreEqual((3, 0, 100), (down, mouse.Offset, mouse.LineCount));
        Assert.AreEqual("redraw|redraw", harness.Screen.TakeCalls());
    }

    [TestMethod]
    public void ScrollTo_WhileFollowing_PausesAndResumes()
    {
        PreviewHarness harness = PreviewHarness.Showing(100);
        harness.Preview.Text.ResetFollowing(true);
        IFzfMousePreview mouse = harness.Preview;

        mouse.ScrollTo(40, follow: false);
        FzfPreviewFollowing away = harness.Preview.Text.Following;
        mouse.ScrollTo(88, follow: true);

        Assert.AreEqual(FzfPreviewFollowing.Paused, away);
        Assert.AreEqual(FzfPreviewFollowing.On, harness.Preview.Text.Following);
        Assert.AreEqual(88, mouse.Offset);
        Assert.AreEqual("redraw|redraw", harness.Screen.TakeCalls());
    }

    [TestMethod]
    public void Resize_AlternativeInUse_ResizesOnlyTheAlternative()
    {
        PreviewHarness harness = new("--preview=seq", "--preview-window=right,<90(up,4)");

        ((IFzfMousePreview)harness.Preview).Resize(7);

        Assert.AreEqual("lay out|redraw", harness.Screen.TakeCalls());
        Assert.AreEqual(FzfPreviewPosition.Up, harness.Preview.ActiveLayout.Position);
        Assert.AreEqual(FzfSize.Fixed(7), harness.Preview.ActiveLayout.Size);
        harness.Screen.Size = 90;
        harness.Preview.LayOutAgain();
        Assert.AreEqual(FzfSize.Percent(50), harness.Preview.ActiveLayout.Size);
    }
}
