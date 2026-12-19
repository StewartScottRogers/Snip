using System.Text;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Terminal.UnitTests.Screen;

/// <summary>AnsiScreen: text, C0 controls, wrapping, wide characters and combining marks.</summary>
[TestClass]
public sealed partial class AnsiScreenTests
{
    [TestMethod]
    public void Constructor_NewScreen_IsBlankWithTheCursorHome()
    {
        AnsiScreen screen = new(new TerminalSize(4, 2));

        Assert.AreEqual(new TerminalSize(4, 2), screen.Size);
        Assert.AreEqual(new ScreenFrame(new TerminalSize(4, 2)), screen.Frame);
        Assert.AreSame(screen.PrimaryFrame, screen.Frame);
        Assert.AreEqual(0, screen.CursorRow);
        Assert.AreEqual(0, screen.CursorColumn);
        Assert.AreEqual(CellStyle.Default, screen.CurrentStyle);
        Assert.AreEqual(0, screen.ScrollRegionTop);
        Assert.AreEqual(1, screen.ScrollRegionBottom);
    }

    [TestMethod]
    public void Constructor_NoColumns_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new AnsiScreen(new TerminalSize(0, 2)));
    }

    [TestMethod]
    public void Constructor_NoRows_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new AnsiScreen(new TerminalSize(2, 0)));
    }

    [TestMethod]
    public void Write_Text_FillsCellsAndAdvancesTheCursor()
    {
        AnsiScreen screen = Replay(5, 2, "ab");

        Assert.AreEqual("ab   \n     ", screen.Frame.ToString());
        Assert.AreEqual(new ScreenCell("a", 1, CellStyle.Default), screen.Frame[0, 0]);
        Assert.AreEqual(2, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_CarriageReturnAndLineFeed_LineFeedKeepsTheColumn()
    {
        AnsiScreen screen = Replay(4, 3, "ab\ncd\rx");

        Assert.AreEqual("ab  \nx cd\n    ", screen.Frame.ToString());
        Assert.AreEqual(1, screen.CursorRow);
        Assert.AreEqual(1, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_VerticalTabAndFormFeed_MoveDownLikeLineFeed()
    {
        AnsiScreen screen = Replay(3, 3, "a\vb\fc");

        Assert.AreEqual("a  \n b \n  c", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_Backspace_MovesLeftAndStopsAtTheFirstColumn()
    {
        AnsiScreen screen = Replay(4, 1, "ab\bx\b\b\b\by");

        Assert.AreEqual("yx  ", screen.Frame.RowText(0));
        Assert.AreEqual(1, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_Tab_MovesToTheNextEighthColumnAndStopsAtTheLast()
    {
        AnsiScreen screen = Replay(12, 1, "a\tb\tc");

        Assert.AreEqual("a       b  c", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_OtherControlBytes_AreIgnored()
    {
        AnsiScreen screen = Replay(3, 1, "a\a\0\u007fb");

        Assert.AreEqual("ab ", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_PastTheLastColumn_WrapsToTheNextLine()
    {
        AnsiScreen screen = Replay(3, 2, "abc");

        Assert.AreEqual(0, screen.CursorRow);
        Assert.AreEqual(2, screen.CursorColumn);

        screen.Write("d"u8);

        Assert.AreEqual("abc\nd  ", screen.Frame.ToString());
        Assert.AreEqual(1, screen.CursorRow);
        Assert.AreEqual(1, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_CarriageReturnAfterAFullLine_CancelsThePendingWrap()
    {
        AnsiScreen screen = Replay(3, 2, "abc\rx");

        Assert.AreEqual("xbc\n   ", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_WrapOff_OverwritesTheLastColumn()
    {
        AnsiScreen screen = Replay(3, 2, "\e[?7labcde");

        Assert.IsFalse(screen.IsAutoWrapEnabled);
        Assert.AreEqual("abe\n   ", screen.Frame.ToString());
        Assert.AreEqual(2, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_WrapTurnedOffWhileAWrapIsPending_CancelsIt()
    {
        AnsiScreen screen = Replay(3, 2, "abc\e[?7lx\e[?7h");

        Assert.IsTrue(screen.IsAutoWrapEnabled);
        Assert.AreEqual("abx\n   ", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_PastTheBottom_ScrollsTheScreenUp()
    {
        AnsiScreen screen = Replay(3, 2, "a\r\nb\r\nc");

        Assert.AreEqual("b  \nc  ", screen.Frame.ToString());
        Assert.AreEqual(1, screen.CursorRow);
    }

    [TestMethod]
    public void Write_WrapOnTheBottomLine_ScrollsTheScreenUp()
    {
        AnsiScreen screen = Replay(2, 2, "abcde");

        Assert.AreEqual("cd\ne ", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_WideCharacter_TakesTwoCells()
    {
        AnsiScreen screen = Replay(5, 1, "a界b");

        Assert.AreEqual(new ScreenCell("界", 2, CellStyle.Default), screen.Frame[0, 1]);
        Assert.AreEqual(ScreenCell.Continuation, screen.Frame[0, 2]);
        Assert.AreEqual("b", screen.Frame[0, 3].Grapheme);
        Assert.AreEqual(4, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_WideCharacterAtTheLastColumn_WrapsWhole()
    {
        AnsiScreen screen = Replay(3, 2, "ab界");

        Assert.AreEqual("ab \n界 ", screen.Frame.ToString());
        Assert.AreEqual(1, screen.CursorRow);
        Assert.AreEqual(2, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_WideCharacterFillingTheLine_LeavesAWrapPending()
    {
        AnsiScreen screen = Replay(3, 2, "a界x");

        Assert.AreEqual("a界\nx  ", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_WideCharacterAtTheLastColumnWithWrapOff_IsDropped()
    {
        AnsiScreen screen = Replay(3, 1, "\e[?7lab界");

        Assert.AreEqual("ab ", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_WideCharacterWiderThanTheScreen_IsDropped()
    {
        AnsiScreen screen = Replay(1, 2, "界a");

        Assert.AreEqual("a\n ", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_NarrowCharacterOverTheRightHalfOfAWideOne_BlanksTheLeftHalf()
    {
        AnsiScreen screen = Replay(4, 1, "界\e[2Gx");

        Assert.AreEqual(ScreenCell.Blank, screen.Frame[0, 0]);
        Assert.AreEqual(" x  ", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_NarrowCharacterOverTheLeftHalfOfAWideOne_BlanksTheRightHalf()
    {
        AnsiScreen screen = Replay(4, 1, "界\rx");

        Assert.AreEqual(ScreenCell.Blank, screen.Frame[0, 1]);
        Assert.AreEqual("x   ", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_CombiningMark_JoinsThePreviousCell()
    {
        AnsiScreen screen = Replay(4, 1, "e\u0301x");

        Assert.AreEqual(new ScreenCell("e\u0301", 1, CellStyle.Default), screen.Frame[0, 0]);
        Assert.AreEqual("x", screen.Frame[0, 1].Grapheme);
        Assert.AreEqual(2, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_ZeroWidthJoinerAndEmojiSequence_StayInOneWideCell()
    {
        AnsiScreen screen = Replay(4, 1, "\U0001F468\u200D\U0001F469");

        Assert.AreEqual("\U0001F468\u200D", screen.Frame[0, 0].Grapheme);
        Assert.AreEqual("\U0001F469", screen.Frame[0, 2].Grapheme);
    }

    [TestMethod]
    public void Write_CombiningMarkOnAFullLine_JoinsTheLastCell()
    {
        AnsiScreen screen = Replay(2, 2, "ab\u0301");

        Assert.AreEqual("ab\u0301\n  ", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_CombiningMarkAfterACursorMove_IsDropped()
    {
        AnsiScreen screen = Replay(3, 1, "a\r\u0301");

        Assert.AreEqual("a  ", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_CombiningMarkFirst_IsDropped()
    {
        AnsiScreen screen = Replay(3, 1, "\u0301a");

        Assert.AreEqual("a  ", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_CombiningMarkAfterAnEscapeSequence_IsDropped()
    {
        AnsiScreen screen = Replay(3, 1, "a\e7\u0301b\e[m\u0301");

        Assert.AreEqual("ab ", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_CombiningMarkAfterADroppedCharacter_IsDropped()
    {
        AnsiScreen screen = Replay(1, 1, "a\b界\u0301");

        Assert.AreEqual("a", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_C1ControlCharacter_IsIgnored()
    {
        AnsiScreen screen = Replay(3, 1, "a\u0085b");

        Assert.AreEqual("ab ", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_MalformedUtf8_ShowsReplacementCharacters()
    {
        AnsiScreen screen = new(new TerminalSize(8, 1));

        screen.Write([0x61, 0xE2, 0x96, 0x62, 0xFF, 0x80, 0xE2, 0xC3, 0xA9]);

        Assert.AreEqual("a\uFFFDb\uFFFD\uFFFD\uFFFDé ", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_Utf8SplitAcrossWrites_IsPutBackTogether()
    {
        AnsiScreen screen = new(new TerminalSize(3, 1));
        byte[] bytes = Encoding.UTF8.GetBytes("é▌");

        foreach (byte value in bytes)
        {
            screen.Write([value]);
        }

        Assert.AreEqual("é▌ ", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_IncompleteUtf8BeforeAnEscape_ShowsAReplacementCharacter()
    {
        AnsiScreen screen = new(new TerminalSize(3, 1));

        screen.Write([0xE2, 0x96, 0x1B, 0x5B, 0x6D, 0x61]);

        Assert.AreEqual("\uFFFDa ", screen.Frame.RowText(0));
    }

    private static AnsiScreen Replay(int columns, int rows, string output)
    {
        AnsiScreen screen = new(new TerminalSize(columns, rows));
        screen.Write(Encoding.UTF8.GetBytes(output));
        return screen;
    }
}
