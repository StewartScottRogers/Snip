using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>What <see cref="FzfSectionBorderPainter"/> draws beside the borders. Measured on 2026-12-23 on the pinned fzf 0.76.0's screen (linux_amd64).</summary>
[TestClass]
public sealed class FzfSectionBorderPainterTests
{
    [TestMethod]
    public void Paint_InputWithoutABorderUnderABorderedList_BlanksTheColumnsBesideItOnItsBackground()
    {
        ScreenFrame frame = new SectionPainting(40, 16, "--color=list-bg:5", "--list-border", "--header=H", "--header-border=inline").Paint().Frame;

        Assert.AreEqual(new ScreenCell(" ", 1, new CellStyle(TerminalColour.Default, TerminalColour.FromAnsi(5), CellAttributes.None)), frame[15, 0]);
        Assert.AreEqual(frame[15, 0], frame[14, 1]);
    }
}
