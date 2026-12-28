using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// <see cref="FzfPreviewPainter"/> on graphics, as the pinned fzf 0.76.0 placed them on a pseudo-terminal that reports no
/// pixel height (measured in a Linux container, 2026-12-27). The preview of a screen of 40 columns by 10 rows has 8 rows
/// of 16 columns from row 1, column 22.
/// </summary>
[TestClass]
public sealed class FzfPreviewPainterGraphicsTests
{
    private const string Sixel = "\u001bPq#0;2;0;0;0#0~~~-~~~\u001b\\";
    private const string Iterm2 = "\u001b]1337;File=inline=1:QUJD\u0007";
    private const string Kitty = "\u001b_Ga=T,f=100;QUJD\u001b\\";

    private static readonly ScreenArea Content = new(1, 22, 8, 16);

    [TestMethod]
    public void Paint_ASixelImageOnTheFirstRow_PutsItThereAndDrawsNothingAfterIt()
    {
        PreviewPainting painting = new(10);

        bool isScrollable = painting.Paint(new FzfPreviewView([Sixel + "\n", "after\n"], 0) { Print = 7 });

        Assert.IsTrue(isScrollable);
        Assert.AreEqual(new ScreenPassThrough(1, 22, Sixel, Content, 7), painting.Frame.PassThroughs.Single());
        Assert.IsFalse(painting.Frame.ToString().Contains("after", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Paint_ASixelImageBelowTheFirstRow_DrawsFzfsFrameOfDashesInItsPlace()
    {
        PreviewPainting painting = new(10);

        bool isScrollable = painting.Paint("head\n", Sixel + "\n", "after\n");

        Assert.IsTrue(isScrollable);
        Assert.IsEmpty(painting.Frame.PassThroughs);
        string[] rows = painting.Rows();
        StringAssert.Contains(rows[2], "┌╌╌╌╌╌╌╌╌╌╌╌╌╌╌┐");
        foreach (string row in rows[3..9])
        {
            StringAssert.Contains(row, "╎              ╎");
        }
    }

    [TestMethod]
    public void Paint_AnImageBelowTheFirstRowWithoutUnicode_DrawsTheFrameInAscii()
    {
        PreviewPainting painting = new(10, "--no-unicode");

        painting.Paint("head\n", Iterm2 + "\n");

        StringAssert.Contains(painting.Rows()[2], "+--------------+");
        StringAssert.Contains(painting.Rows()[3], "|              |");
    }

    [TestMethod]
    public void Paint_AnImageInAPreviewOfOneColumn_CutsTheFrameToIt()
    {
        PreviewPainting painting = new(10, "--preview-window=1");

        painting.Paint("head\n", Sixel + "\n");

        Assert.AreEqual("┌", painting.Frame[painting.Section.Content.Top + 1, painting.Section.Content.Left].Grapheme);
    }

    [TestMethod]
    public void Paint_AnIterm2ImageOnTheFirstRow_PutsItThere()
    {
        PreviewPainting painting = new(10);

        painting.Paint(Iterm2 + "\n");

        Assert.AreEqual(new ScreenPassThrough(1, 22, Iterm2, Content, 0), painting.Frame.PassThroughs.Single());
    }

    [TestMethod]
    public void Paint_AnImageInTmuxsWrapperBelowText_DrawsTheFrameOfDashes()
    {
        PreviewPainting painting = new(10);

        painting.Paint("head\n", "\u001bPtmux;\u001b\u001bPq~\u001b\u001b\\\u001b\\\n");

        Assert.IsEmpty(painting.Frame.PassThroughs);
        StringAssert.Contains(painting.Rows()[2], "┌");
    }

    [TestMethod]
    public void Paint_AKittySequenceBelowText_PutsItAtTheLineAndDrawsTheRest()
    {
        PreviewPainting painting = new(10);

        painting.Paint("head\n", Kitty + "tail\n", "after\n");

        Assert.AreEqual(new ScreenPassThrough(2, 22, Kitty, Content, 0), painting.Frame.PassThroughs.Single());
        StringAssert.Contains(painting.Rows()[2], "tail");
        StringAssert.Contains(painting.Rows()[3], "after");
    }

    [TestMethod]
    public void Paint_LinesOfNothingButPassThroughs_TakeNoRows()
    {
        PreviewPainting painting = new(10);

        painting.Paint(Kitty + "\n", Kitty + "\n", "text\n");

        Assert.AreEqual(2, painting.Frame.PassThroughs.Count(passThrough => passThrough.Row == 1));
        StringAssert.Contains(painting.Rows()[1], "text");
    }

    [TestMethod]
    [DataRow("\u001b_Ga=T;\u0001\u001b\\", DisplayName = "A control character in Kitty data")]
    [DataRow("\u001bPq~\u001b[2J\u001b\\", DisplayName = "A control sequence in Sixel data")]
    [DataRow("\u001b]1337;File=é\u0007", DisplayName = "Not ASCII")]
    [DataRow("\u001bPtmux;\u001b\u001b]1337;A\u001bA\u0007\u001b\\", DisplayName = "A lone ESC inside tmux's wrapper")]
    [DataRow("\u001b]52;c;QUJD\u0007", DisplayName = "The clipboard")]
    [DataRow("\u001bPq~~~", DisplayName = "Sixel that never ends")]
    [DataRow("\u001b_Ga=T;QUJD", DisplayName = "Kitty that never ends")]
    public void Paint_WhatFzfDoesNotPassOn_ReachesNeitherThePassThroughsNorACell(string sequence)
    {
        PreviewPainting painting = new(10);

        painting.Paint("a" + sequence + "\n");

        Assert.IsEmpty(painting.Frame.PassThroughs);
        Assert.IsFalse(painting.Frame.ToString().Any(character => char.IsControl(character) && character != '\n'));
    }

    [TestMethod]
    public void Paint_AHugeSequenceThatNeverEnds_IsCutToTheRowWithoutPassingItOn()
    {
        PreviewPainting painting = new(10, "--preview-window=nowrap");

        painting.Paint("\u001bPq" + new string('~', 4_000_000) + "\n", "after\n");

        Assert.IsEmpty(painting.Frame.PassThroughs);
        StringAssert.Contains(painting.Rows()[2], "after");
    }

    [TestMethod]
    public void Paint_KittyUnderTmux_WrapsItAndKeepsItsCarriageReturnOutside()
    {
        PreviewPainting painting = new(10);
        FzfPreviewSettings underTmux = painting.Settings with { IsInTmux = true };

        new FzfPreviewPainter(underTmux, painting.Styles).Paint(
            painting.Frame, painting.Section, painting.Layout.ActivePreview, new FzfPreviewView([Kitty + "\r\n", Sixel + "\n"], 0));

        CollectionAssert.AreEqual(
            new[] { "\u001bPtmux;\u001b\u001b_Ga=T,f=100;QUJD\u001b\u001b\\\u001b\\\r", Sixel },
            painting.Frame.PassThroughs.Select(passThrough => passThrough.Sequence).ToArray());
    }

    [TestMethod]
    public void Paint_AHeaderWithAnIterm2CommandThatIsNoImage_StopsTheHeaderThereAndGoesOnInTheLastRow()
    {
        // As fzf: a command other than File is no image to the header's test, but takes the window's height when drawn.
        PreviewPainting painting = new(10, "--preview-window=~1");
        string[] lines = ["\u001b]1337;SetMark\u0007one\n", .. Enumerable.Range(2, 12).Select(number => $"line {number}\n")];

        painting.Paint(new FzfPreviewView(lines, 1));

        Assert.AreEqual(1, painting.Frame.PassThroughs.Single().Row);
        Assert.IsFalse(painting.Frame.ToString().Contains("one", StringComparison.Ordinal));
        StringAssert.Contains(painting.Rows()[8], "line 2");
    }

    [TestMethod]
    [DataRow(Sixel, false)]
    [DataRow(Iterm2, false)]
    [DataRow("\u001b]1337;MultipartFile=inline=1\u0007", false)]
    [DataRow(Kitty, false)]
    [DataRow("\u001b_Ga=p,i=1\u001b\\", false)]
    [DataRow("\u001bPtmux;\u001b\u001b_Ga=T\u001b\u001b\\\u001b\\", false)]
    [DataRow("\u001b_Ga=d\u001b\\", true)]
    [DataRow("plain", true)]
    public void Paint_HeaderLines_StayFixedUnlessTheyHoldAnImage(string first, bool staysFixed)
    {
        PreviewPainting painting = new(10, "--preview-window=~1");
        string[] lines = [first + "one\n", .. Enumerable.Range(2, 12).Select(number => $"line {number}\n")];

        painting.Paint(new FzfPreviewView(lines, 3));

        Assert.AreEqual(staysFixed, painting.Rows()[1].Contains("one", StringComparison.Ordinal));
    }
}
