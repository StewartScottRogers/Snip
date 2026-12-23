using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Terminal.UnitTests.Screen;

/// <summary>AnsiScreen: erase, insert and delete lines, scrolling, scroll regions and SGR.</summary>
public sealed partial class AnsiScreenTests
{
    private const string ThreeRows = "abcd\r\nefgh\r\nijkl";

    [TestMethod]
    [DataRow("\e[2;2H\e[K", "abcd\ne   \nijkl")]
    [DataRow("\e[2;2H\e[0K", "abcd\ne   \nijkl")]
    [DataRow("\e[2;2H\e[1K", "abcd\n  gh\nijkl")]
    [DataRow("\e[2;2H\e[2K", "abcd\n    \nijkl")]
    [DataRow("\e[2;2H\e[5K", "abcd\nefgh\nijkl")]
    [DataRow("\e[2;2H\e[X", "abcd\ne gh\nijkl")]
    [DataRow("\e[2;2H\e[2X", "abcd\ne  h\nijkl")]
    [DataRow("\e[2;2H\e[9X", "abcd\ne   \nijkl")]
    [DataRow("\e[2;2H\e[J", "abcd\ne   \n    ")]
    [DataRow("\e[2;2H\e[1J", "    \n  gh\nijkl")]
    [DataRow("\e[2;2H\e[2J", "    \n    \n    ")]
    [DataRow("\e[2;2H\e[3J", "    \n    \n    ")]
    [DataRow("\e[2;2H\e[5J", "abcd\nefgh\nijkl")]
    public void Write_Erase_BlanksTheNamedCells(string erase, string expected)
    {
        AnsiScreen screen = Replay(4, 3, ThreeRows + erase);

        Assert.AreEqual(expected, screen.Frame.ToString());
        Assert.AreEqual(1, screen.CursorRow);
        Assert.AreEqual(1, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_EraseWithABackground_FillsWithThatBackgroundOnly()
    {
        AnsiScreen screen = Replay(3, 1, "abc\r\e[1;4;41m\e[K");

        CellStyle erased = new(TerminalColour.Default, TerminalColour.FromAnsi(1), CellAttributes.None);
        Assert.AreEqual(new ScreenCell(" ", 1, erased), screen.Frame[0, 2]);
    }

    [TestMethod]
    public void Write_EraseStartingOnTheRightHalfOfAWideCharacter_BlanksItWhole()
    {
        AnsiScreen screen = Replay(4, 1, "a界b\e[3G\e[K");

        Assert.AreEqual("a   ", screen.Frame.RowText(0));
        Assert.AreEqual(ScreenCell.Blank, screen.Frame[0, 2]);
    }

    [TestMethod]
    public void Write_EraseEndingOnTheLeftHalfOfAWideCharacter_BlanksItWhole()
    {
        AnsiScreen screen = Replay(4, 1, "a界b\e[2G\e[1K");

        Assert.AreEqual("   b", screen.Frame.RowText(0));
    }

    [TestMethod]
    [DataRow("\e[2;1H\e[L", "abcd\n    \nefgh")]
    [DataRow("\e[2;1H\e[2L", "abcd\n    \n    ")]
    [DataRow("\e[2;1H\e[9L", "abcd\n    \n    ")]
    [DataRow("\e[2;3H\e[M", "abcd\nijkl\n    ")]
    [DataRow("\e[1;1H\e[2M", "ijkl\n    \n    ")]
    [DataRow("\e[S", "efgh\nijkl\n    ")]
    [DataRow("\e[2S", "ijkl\n    \n    ")]
    [DataRow("\e[T", "    \nabcd\nefgh")]
    [DataRow("\e[9T", "    \n    \n    ")]
    public void Write_InsertDeleteAndScroll_MoveTheRows(string sequence, string expected)
    {
        AnsiScreen screen = Replay(4, 3, ThreeRows + sequence);

        Assert.AreEqual(expected, screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_InsertLines_ReturnsTheCursorToTheFirstColumn()
    {
        AnsiScreen screen = Replay(4, 3, ThreeRows + "\e[2;3H\e[L");

        Assert.AreEqual(1, screen.CursorRow);
        Assert.AreEqual(0, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_ScrollRegion_IsSetAndHomesTheCursor()
    {
        AnsiScreen screen = Replay(4, 5, "\e[3;3H\e[2;4r");

        Assert.AreEqual(1, screen.ScrollRegionTop);
        Assert.AreEqual(3, screen.ScrollRegionBottom);
        Assert.AreEqual(0, screen.CursorRow);
        Assert.AreEqual(0, screen.CursorColumn);
    }

    [TestMethod]
    [DataRow("\e[3;2r")]
    [DataRow("\e[3;3r")]
    public void Write_ScrollRegionWithTopNotAboveBottom_IsIgnored(string sequence)
    {
        AnsiScreen screen = Replay(4, 5, "\e[3;3H" + sequence);

        Assert.AreEqual(0, screen.ScrollRegionTop);
        Assert.AreEqual(4, screen.ScrollRegionBottom);
        Assert.AreEqual(2, screen.CursorRow);
    }

    [TestMethod]
    public void Write_ScrollRegionPastTheBottom_EndsAtTheLastRow()
    {
        AnsiScreen screen = Replay(4, 5, "\e[2;99r");

        Assert.AreEqual(4, screen.ScrollRegionBottom);
    }

    [TestMethod]
    public void Write_ScrollRegionReset_CoversTheWholeScreen()
    {
        AnsiScreen screen = Replay(4, 5, "\e[2;3r\e[r");

        Assert.AreEqual(0, screen.ScrollRegionTop);
        Assert.AreEqual(4, screen.ScrollRegionBottom);
    }

    [TestMethod]
    public void Write_LineFeedAtTheRegionBottom_ScrollsOnlyTheRegion()
    {
        AnsiScreen screen = Replay(2, 4, "a\r\nb\r\nc\r\nd\e[2;3r\e[3;1H\nx");

        Assert.AreEqual("a \nc \nx \nd ", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_LineFeedOnTheLastRowBelowTheRegion_StaysThere()
    {
        AnsiScreen screen = Replay(2, 4, "\e[1;2r\e[4;1Ha\nb");

        Assert.AreEqual("  \n  \n  \nab", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_InsertAndDeleteLinesOutsideTheRegion_DoNothing()
    {
        AnsiScreen screen = Replay(4, 3, ThreeRows + "\e[2;3r\e[1;1H\e[L\e[M");

        Assert.AreEqual("abcd\nefgh\nijkl", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_ReverseIndexAtTheRegionTop_ScrollsOnlyTheRegion()
    {
        AnsiScreen screen = Replay(4, 3, ThreeRows + "\e[2;3r\e[2;1H\eM");

        Assert.AreEqual("abcd\n    \nefgh", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_ScrollingAWideCharacter_MovesItWhole()
    {
        AnsiScreen screen = Replay(3, 2, "a\r\n界\r\n");

        Assert.AreEqual(new ScreenCell("界", 2, CellStyle.Default), screen.Frame[0, 0]);
        Assert.AreEqual(ScreenCell.Continuation, screen.Frame[0, 1]);
    }

    [TestMethod]
    public void Write_Sgr_StylesTheCellsWrittenAfterIt()
    {
        AnsiScreen screen = Replay(6, 1, "\e[1;38;5;161;48;2;1;2;3ma\e[22;39mb\e[mc");

        Assert.AreEqual(new CellStyle(TerminalColour.FromAnsi(161), TerminalColour.FromRgb(1, 2, 3), CellAttributes.Bold), screen.Frame[0, 0].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.Default, TerminalColour.FromRgb(1, 2, 3), CellAttributes.None), screen.Frame[0, 1].Style);
        Assert.AreEqual(CellStyle.Default, screen.Frame[0, 2].Style);
    }
}
