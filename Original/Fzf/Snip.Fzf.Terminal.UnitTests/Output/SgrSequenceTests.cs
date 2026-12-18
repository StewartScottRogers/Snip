using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Output;

namespace Snip.Fzf.Terminal.UnitTests.Output;

/// <summary>SgrSequence: one reset-first SGR sequence per style, colours written as fzf writes them.</summary>
[TestClass]
public sealed class SgrSequenceTests
{
    [TestMethod]
    public void For_DefaultStyle_IsAReset()
    {
        Assert.AreEqual("\u001b[0m", SgrSequence.For(CellStyle.Default));
    }

    [TestMethod]
    public void For_EveryAttribute_WritesEachCodeInOrder()
    {
        CellAttributes all = CellAttributes.Bold | CellAttributes.Dim | CellAttributes.Italic | CellAttributes.Underline
            | CellAttributes.Blink | CellAttributes.Reverse | CellAttributes.Strikethrough;

        string sequence = SgrSequence.For(new CellStyle(TerminalColour.Default, TerminalColour.Default, all));

        Assert.AreEqual("\u001b[0;1;2;3;4;5;7;9m", sequence);
    }

    [TestMethod]
    [DataRow((byte)0, "\u001b[0;30;40m")]
    [DataRow((byte)7, "\u001b[0;37;47m")]
    [DataRow((byte)8, "\u001b[0;90;100m")]
    [DataRow((byte)15, "\u001b[0;97;107m")]
    [DataRow((byte)16, "\u001b[0;38;5;16;48;5;16m")]
    [DataRow((byte)255, "\u001b[0;38;5;255;48;5;255m")]
    public void For_AnsiColour_UsesTheBasicBrightOrExtendedForm(byte index, string expected)
    {
        TerminalColour colour = TerminalColour.FromAnsi(index);

        Assert.AreEqual(expected, SgrSequence.For(new CellStyle(colour, colour, CellAttributes.None)));
    }

    [TestMethod]
    public void For_RgbColours_WritesTheTwentyFourBitForm()
    {
        CellStyle style = new(TerminalColour.FromRgb(1, 2, 3), TerminalColour.FromRgb(250, 128, 0), CellAttributes.Bold);

        Assert.AreEqual("\u001b[0;1;38;2;1;2;3;48;2;250;128;0m", SgrSequence.For(style));
    }
}
