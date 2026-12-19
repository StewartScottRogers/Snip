using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.UnitTests.Model;

[TestClass]
public sealed class ScreenFrameTests
{
    private static readonly TerminalSize FourByTwo = new(4, 2);
    private static readonly CellStyle BoldRed = new(TerminalColour.FromAnsi(1), TerminalColour.Default, CellAttributes.Bold);

    [TestMethod]
    public void Constructor_NewFrame_IsFilledWithBlankCells()
    {
        ScreenFrame frame = new(FourByTwo);

        Assert.AreEqual(FourByTwo, frame.Size);
        Assert.AreEqual(ScreenCell.Blank, frame[1, 3]);
        Assert.AreEqual("    \n    ", frame.ToString());
    }

    [TestMethod]
    public void Constructor_NegativeColumns_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new ScreenFrame(new TerminalSize(-1, 2)));
    }

    [TestMethod]
    public void Constructor_NegativeRows_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new ScreenFrame(new TerminalSize(2, -1)));
    }

    [TestMethod]
    public void Equals_SameCells_AreEqual()
    {
        ScreenFrame first = Frame(("a", 1, BoldRed));
        ScreenFrame second = Frame(("a", 1, BoldRed));

        Assert.AreEqual(first, second);
        Assert.IsTrue(first.Equals((object)second));
        Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
    }

    [TestMethod]
    public void Equals_ChangedStyle_Differ()
    {
        ScreenFrame first = Frame(("a", 1, BoldRed));
        ScreenFrame second = Frame(("a", 1, BoldRed with { Attributes = CellAttributes.Underline }));

        Assert.AreNotEqual(first, second);
    }

    [TestMethod]
    public void Equals_ChangedColour_Differ()
    {
        ScreenFrame first = Frame(("a", 1, BoldRed));
        ScreenFrame second = Frame(("a", 1, BoldRed with { Foreground = TerminalColour.FromRgb(255, 0, 0) }));

        Assert.AreNotEqual(first, second);
    }

    [TestMethod]
    public void Equals_WideGraphemeInOneCell_Differ()
    {
        ScreenFrame first = Frame(("a", 1, CellStyle.Default));
        ScreenFrame second = Frame(("世", 2, CellStyle.Default));

        Assert.AreNotEqual(first, second);
    }

    [TestMethod]
    public void Equals_DifferentSize_Differ()
    {
        Assert.AreNotEqual(new ScreenFrame(FourByTwo), new ScreenFrame(new TerminalSize(2, 4)));
    }

    [TestMethod]
    public void Equals_Null_IsFalse()
    {
        Assert.IsFalse(new ScreenFrame(FourByTwo).Equals(null));
        Assert.IsFalse(new ScreenFrame(FourByTwo).Equals("frame"));
    }

    [TestMethod]
    public void Put_WideCell_PutsContinuationToItsRight()
    {
        ScreenFrame frame = new(FourByTwo);

        frame.Put(0, 1, new ScreenCell("世", 2, CellStyle.Default));

        Assert.AreEqual(ScreenCell.Continuation, frame[0, 2]);
        Assert.AreEqual(" 世 ", frame.RowText(0));
    }

    [TestMethod]
    public void Put_WideCellInLastColumn_Throws()
    {
        ScreenFrame frame = new(FourByTwo);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => frame.Put(0, 3, new ScreenCell("世", 2, CellStyle.Default)));
    }

    [TestMethod]
    [DataRow(-1, 0)]
    [DataRow(2, 0)]
    [DataRow(0, -1)]
    [DataRow(0, 4)]
    public void Indexer_OutsideTheFrame_Throws(int row, int column)
    {
        ScreenFrame frame = new(FourByTwo);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => frame[row, column]);
    }

    [TestMethod]
    public void RowText_RowWithText_RunsGraphemesTogether()
    {
        ScreenFrame frame = Frame(("e\u0301", 1, CellStyle.Default));

        Assert.AreEqual("e\u0301   ", frame.RowText(0));
        Assert.AreEqual("    ", frame.RowText(1));
    }

    private static ScreenFrame Frame((string Grapheme, int Width, CellStyle Style) firstCell)
    {
        ScreenFrame frame = new(FourByTwo);
        frame.Put(0, 0, new ScreenCell(firstCell.Grapheme, firstCell.Width, firstCell.Style));
        return frame;
    }
}
