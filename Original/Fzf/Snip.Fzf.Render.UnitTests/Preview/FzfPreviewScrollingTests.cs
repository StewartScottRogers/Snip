using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Render.Theme;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// <see cref="FzfPreviewScrolling"/> on a preview of 16 columns by 6 rows; the offsets of <c>~N</c>, <c>+SCROLL</c>, <c>follow</c> and
/// <c>cycle</c> were read from fzf 0.76.0's scroll position (<c>offset+1/lines</c>).
/// </summary>
[TestClass]
public sealed class FzfPreviewScrollingTests
{
    private static readonly string[] WrapLines =
    [
        "the quick brown fox jumps over the lazy dog and then some\n", "abcdefghijklmnopqrstuvwxyzabcdefghijklmnopqrstuvwxyz\n",
        "x\ty\tz\tw\tv\n", "1234567890123456\n", "12345678901234567\n", "\u001b[31mend",
    ];

    [TestMethod]
    [DataRow("", 0)]
    [DataRow("+5", 4)]
    [DataRow("+{2}", 2)]
    [DataRow("+{2}+2", 4)]
    [DataRow("+{2}-9", 0)]
    [DataRow("+9/2", 5)]
    [DataRow("+9-/2", 5)]
    [DataRow("~2,+9/2", 6)]
    [DataRow("+9/99999999999999999999", 8, DisplayName = "a denominator Go cannot read is none")]
    public void Initial_ScrollExpression_GivesZeroBasedLine(string window, int expected) =>
        Assert.AreEqual(expected, Scrolling(window).Initial(expression => expression.Replace("{2}", "'3'", StringComparison.Ordinal)));

    [TestMethod]
    [DataRow("", 20, 11)]
    [DataRow("~2", 0, 2)]
    [DataRow("~20", 3, 20)]
    public void Constrained_OffsetOutsideTheOutput_GivesNearestLine(string window, int offset, int expected) =>
        Assert.AreEqual(expected, Scrolling(window).Constrained(offset, 12));

    [TestMethod]
    [DataRow("follow", 0, 0, DisplayName = "output that fits")]
    [DataRow("follow", 3, 3, DisplayName = "never back above the offset")]
    [DataRow("follow,~6", 0, 6, DisplayName = "no room below the header")]
    [DataRow("follow,~5", 0, 5, DisplayName = "one row below the header")]
    [DataRow("follow,wrap,~1", 0, 3)]
    [DataRow("follow,wrap-word", 0, 3)]
    public void Following_SixLines_ShowsTheEnd(string window, int offset, int expected) =>
        Assert.AreEqual(expected, Scrolling(window).Following(WrapLines, offset, FzfPreviewSettings.Default, 16));

    [TestMethod]
    [DataRow("follow,~3", 3, DisplayName = "nothing but header")]
    [DataRow("follow,wrap,~1", 1, DisplayName = "all of it fits")]
    public void Following_ThreeShortLines_StartsBelowTheHeader(string window, int expected) =>
        Assert.AreEqual(expected, Scrolling(window).Following(["a\n", "b\n", "c\n"], 0, FzfPreviewSettings.Default, 16));

    [TestMethod]
    public void Following_LastLineTallerThanThePreview_ShowsIt()
    {
        string[] lines = ["a\n", new string('x', 200)];

        Assert.AreEqual(1, Scrolling("follow,wrap").Following(lines, 0, FzfPreviewSettings.Default, 16));
    }

    [TestMethod]
    public void Following_NoColumns_CountsOneRowPerLine()
    {
        FzfPreviewScrolling scrolling = new(SpecOf("follow,wrap"), 2);

        Assert.AreEqual(4, scrolling.Following(WrapLines, 0, FzfPreviewSettings.Default, 0));
    }

    [TestMethod]
    [DataRow("", -1, 0)]
    [DataRow("", 12, 11)]
    [DataRow("cycle", -1, 11)]
    [DataRow("cycle", 12, 0)]
    [DataRow("cycle,~2", 1, 11)]
    [DataRow("cycle", int.MaxValue, 7, DisplayName = "a start past what an int can cycle")]
    [DataRow("~2000000000", 4, 2000000000, DisplayName = "header lines past the output, measured")]
    [DataRow("cycle,~12", 5, 12, DisplayName = "nothing to cycle through")]
    public void ScrolledTo_PastAnEnd_StopsOrCycles(string window, int offset, int expected) =>
        Assert.AreEqual(expected, Scrolling(window).ScrolledTo(offset, 12));

    [TestMethod]
    [DataRow(5, false)]
    [DataRow(6, true)]
    public void ShowsEnd_LastLineInViewOrNot_TellsWhich(int offset, bool expected) =>
        Assert.AreEqual(expected, Scrolling(string.Empty).ShowsEnd(offset, 12));

    /// <summary>With more lines than rows, fzf 0.76.0 does not take an offset held at a huge header for the end.</summary>
    [TestMethod]
    public void ShowsEnd_HeaderOfTheLargestInt_IsNotTheEnd() =>
        Assert.IsFalse(Scrolling("~2147483647").ShowsEnd(int.MaxValue, 12));

    private static FzfPreviewScrolling Scrolling(string window) => new(SpecOf(window), 6);

    private static FzfPreviewWindowSpec SpecOf(string window) =>
        FzfPreviewWindowSpec.From(FzfStylesMeasured.OptionsOf("--preview-window=" + window), FzfBorderStyles.UnixDefault);
}
