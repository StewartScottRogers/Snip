using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

[TestClass]
public sealed class FzfRowWriterTests
{
    [TestMethod]
    public void Write_TextPastTheLastColumn_DropsWhatDoesNotFit()
    {
        ScreenFrame frame = new(new TerminalSize(5, 1));
        FzfRowWriter writer = new(frame, 0, 1, 3);

        writer.Write("a日本", CellStyle.Default);

        Assert.AreEqual(" a日 ", frame.RowText(0));
        Assert.AreEqual(5, writer.Column);
    }

    [TestMethod]
    public void Write_GraphemeOfNoWidth_IsNotDrawn()
    {
        ScreenFrame frame = new(new TerminalSize(3, 1));
        FzfRowWriter writer = new(frame, 0, 0, 3);

        writer.Write("a\u0007b", CellStyle.Default);

        Assert.AreEqual("ab ", frame.RowText(0));
        Assert.AreEqual(2, writer.Column);
    }

    [TestMethod]
    public void Fill_ToAColumn_WritesSpacesUpToIt()
    {
        ScreenFrame frame = new(new TerminalSize(4, 1));
        frame.Put(0, 3, new ScreenCell("x", 1, CellStyle.Default));
        FzfRowWriter writer = new(frame, 0, 0, 4);
        CellStyle style = new(TerminalColour.FromAnsi(1), TerminalColour.Default, CellAttributes.None);

        writer.Fill(3, style);

        Assert.AreEqual(style, frame[0, 2].Style);
        Assert.AreEqual("x", frame[0, 3].Grapheme);
    }
}
