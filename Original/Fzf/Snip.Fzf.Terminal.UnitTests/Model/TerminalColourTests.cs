using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.UnitTests.Model;

[TestClass]
public sealed class TerminalColourTests
{
    [TestMethod]
    public void Default_IsTheDefaultKind()
    {
        Assert.AreEqual(TerminalColourKind.Default, TerminalColour.Default.Kind);
        Assert.AreEqual(default, TerminalColour.Default);
    }

    [TestMethod]
    public void FromAnsi_Index_KeepsTheIndex()
    {
        TerminalColour colour = TerminalColour.FromAnsi(208);

        Assert.AreEqual(TerminalColourKind.Ansi, colour.Kind);
        Assert.AreEqual(208, colour.Value);
    }

    [TestMethod]
    public void FromRgb_Parts_KeepsEachPart()
    {
        TerminalColour colour = TerminalColour.FromRgb(0x12, 0x34, 0x56);

        Assert.AreEqual(TerminalColourKind.Rgb, colour.Kind);
        Assert.AreEqual(0x123456, colour.Value);
        Assert.AreEqual((byte)0x12, colour.Red);
        Assert.AreEqual((byte)0x34, colour.Green);
        Assert.AreEqual((byte)0x56, colour.Blue);
    }

    [TestMethod]
    public void Equals_AnsiAndRgbWithTheSameValue_Differ()
    {
        Assert.AreNotEqual(TerminalColour.FromAnsi(1), TerminalColour.FromRgb(0, 0, 1));
    }

    [TestMethod]
    public void CellStyleDefault_IsDefaultColoursWithoutAttributes()
    {
        Assert.AreEqual(new CellStyle(TerminalColour.Default, TerminalColour.Default, CellAttributes.None), CellStyle.Default);
    }
}
