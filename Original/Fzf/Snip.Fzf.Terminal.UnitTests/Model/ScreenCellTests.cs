using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.UnitTests.Model;

[TestClass]
public sealed class ScreenCellTests
{
    [TestMethod]
    public void Constructor_Grapheme_KeepsGraphemeWidthAndStyle()
    {
        CellStyle style = new(TerminalColour.Default, TerminalColour.FromAnsi(4), CellAttributes.Reverse);

        ScreenCell cell = new("世", 2, style);

        Assert.AreEqual("世", cell.Grapheme);
        Assert.AreEqual(2, cell.Width);
        Assert.AreEqual(style, cell.Style);
    }

    [TestMethod]
    public void Constructor_EmptyGrapheme_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new ScreenCell(string.Empty, 1, CellStyle.Default));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(3)]
    public void Constructor_WidthNotOneOrTwo_Throws(int width)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new ScreenCell("a", width, CellStyle.Default));
    }

    [TestMethod]
    public void Blank_IsOneSpaceInTheDefaultStyle()
    {
        Assert.AreEqual(new ScreenCell(" ", 1, CellStyle.Default), ScreenCell.Blank);
    }

    [TestMethod]
    public void Continuation_HasNoGraphemeAndNoWidth()
    {
        Assert.AreEqual(string.Empty, ScreenCell.Continuation.Grapheme);
        Assert.AreEqual(0, ScreenCell.Continuation.Width);
        Assert.AreEqual(CellStyle.Default, ScreenCell.Continuation.Style);
    }
}
