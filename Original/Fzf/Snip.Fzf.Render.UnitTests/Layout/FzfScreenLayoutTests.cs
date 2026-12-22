using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Render.Layout.FzfLayoutText;

namespace Snip.Fzf.Render.Layout;

/// <summary>
/// What <see cref="FzfScreenLayout.Compute"/> does beyond the measured screens (<see cref="FzfScreenLayoutMeasuredTests"/>):
/// the header hidden by the <c>toggle-header</c> action, which no option starts with, and where the input's and header's
/// lines are drawn.
/// </summary>
[TestClass]
public sealed class FzfScreenLayoutTests
{
    [TestMethod]
    public void Compute_HeaderHidden_GivesTheHeaderNoLinesOrWindow()
    {
        FzfLayoutSettings settings = SettingsOf("--header=H --header-lines=2 --header-border --header-first") with { HeaderVisible = false };

        FzfScreenLayout layout = FzfScreenLayout.Compute(new TerminalSize(40, 10), settings);

        Assert.AreEqual("L [0,0,40,10]", Describe(layout));
        Assert.AreEqual(0, layout.HeaderLinesInList);
    }

    [TestMethod]
    public void Compute_InputWithAWindow_DrawsNoInputLinesInTheList()
    {
        FzfScreenLayout layout = LayoutOf("--input-border", 40, 10);

        Assert.AreEqual(2, layout.InputLines);
        Assert.AreEqual(0, layout.InputLinesInList);
        Assert.AreEqual(0, layout.HeaderLinesInList);
    }

    [TestMethod]
    public void Compute_ThresholdChoosingAnAlternative_ReportsItAsTheActivePreview()
    {
        FzfScreenLayout layout = LayoutOf("--preview=x --preview-window=right,50%,<60(up,40%)", 40, 10);

        Assert.AreEqual(Options.Typed.PreviewWindow.FzfPreviewPosition.Up, layout.ActivePreview.Position);
    }

    [TestMethod]
    [DataRow("", true)]
    [DataRow("--info=hidden", true)]
    [DataRow("--no-separator", false)]
    [DataRow("--input-border", false)]
    [DataRow("--input-border --separator==", true)]
    public void Compute_Separator_SaysWhetherItIsDrawn(string options, bool expected) =>
        Assert.AreEqual(expected, LayoutOf(options, 40, 10).HasSeparator);

    [TestMethod]
    [DataRow("", 1)]
    [DataRow("--no-scrollbar", 0)]
    [DataRow("--no-scrollbar --list-border", 1)]
    [DataRow("--no-scrollbar --border", 1)]
    [DataRow("--no-scrollbar --preview=x --preview-window=right", 1)]
    [DataRow("--no-scrollbar --preview=x --preview-window=up", 0)]
    [DataRow("--no-scrollbar --preview=x --preview-window=right,hidden", 0)]
    public void Compute_ScrollbarOrRightSide_LeavesItsColumnFree(string options, int expected) =>
        Assert.AreEqual(expected, LayoutOf(options, 40, 10).ScrollbarColumns);

    [TestMethod]
    public void Compute_NullSettings_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfScreenLayout.Compute(new TerminalSize(40, 10), null!));
    }
}
