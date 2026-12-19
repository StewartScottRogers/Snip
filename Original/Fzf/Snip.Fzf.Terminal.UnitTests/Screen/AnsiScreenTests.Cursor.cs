using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Terminal.UnitTests.Screen;

/// <summary>AnsiScreen: cursor moves, saved cursors, modes and sequences that are skipped.</summary>
public sealed partial class AnsiScreenTests
{
    [TestMethod]
    [DataRow("\e[3;5H", 2, 4)]
    [DataRow("\e[3;5f", 2, 4)]
    [DataRow("\e[H", 0, 0)]
    [DataRow("\e[;3H", 0, 2)]
    [DataRow("\e[99;99H", 4, 9)]
    [DataRow("\e[3;5H\e[2A", 0, 4)]
    [DataRow("\e[3;5H\e[A", 1, 4)]
    [DataRow("\e[3;5H\e[9A", 0, 4)]
    [DataRow("\e[3;5H\e[B", 3, 4)]
    [DataRow("\e[3;5H\e[9B", 4, 4)]
    [DataRow("\e[3;5H\e[3C", 2, 7)]
    [DataRow("\e[3;5H\e[99C", 2, 9)]
    [DataRow("\e[3;5H\e[2D", 2, 2)]
    [DataRow("\e[3;5H\e[0D", 2, 3)]
    [DataRow("\e[3;5H\e[99D", 2, 0)]
    [DataRow("\e[3;5H\e[E", 3, 0)]
    [DataRow("\e[3;5H\e[2F", 0, 0)]
    [DataRow("\e[3;5H\e[G", 2, 0)]
    [DataRow("\e[3;5H\e[40G", 2, 9)]
    [DataRow("\e[3;5H\e[5d", 4, 4)]
    public void Write_CursorMove_PutsTheCursorThere(string output, int row, int column)
    {
        AnsiScreen screen = Replay(10, 5, output);

        Assert.AreEqual(row, screen.CursorRow);
        Assert.AreEqual(column, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_CursorMoveAfterAFullLine_CancelsThePendingWrap()
    {
        AnsiScreen screen = Replay(3, 2, "abc\e[Dx");

        Assert.AreEqual("axc\n   ", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_CursorUpInsideAScrollRegion_StopsAtItsTop()
    {
        AnsiScreen screen = Replay(4, 6, "\e[2;5r\e[4;1H\e[9A");

        Assert.AreEqual(1, screen.CursorRow);
    }

    [TestMethod]
    public void Write_CursorUpAboveAScrollRegion_StopsAtTheScreenTop()
    {
        AnsiScreen screen = Replay(4, 6, "\e[3;5r\e[2;1H\e[9A");

        Assert.AreEqual(0, screen.CursorRow);
    }

    [TestMethod]
    public void Write_CursorDownInsideAScrollRegion_StopsAtItsBottom()
    {
        AnsiScreen screen = Replay(4, 6, "\e[2;4r\e[3;1H\e[9B");

        Assert.AreEqual(3, screen.CursorRow);
    }

    [TestMethod]
    public void Write_CursorDownBelowAScrollRegion_StopsAtTheScreenBottom()
    {
        AnsiScreen screen = Replay(4, 6, "\e[2;4r\e[5;1H\e[9B");

        Assert.AreEqual(5, screen.CursorRow);
    }

    [TestMethod]
    public void Write_SaveAndRestoreCursorWithEscape_RestoresPositionAndStyle()
    {
        AnsiScreen screen = Replay(6, 3, "\e[2;3H\e[1m\e7\e[H\e[0mx\e8y");

        Assert.AreEqual(1, screen.CursorRow);
        Assert.AreEqual(3, screen.CursorColumn);
        Assert.AreEqual(CellAttributes.Bold, screen.Frame[1, 2].Style.Attributes);
        Assert.AreEqual(CellStyle.Default, screen.Frame[0, 0].Style);
    }

    [TestMethod]
    public void Write_SaveAndRestoreCursorWithControlSequence_RestoresThePosition()
    {
        AnsiScreen screen = Replay(6, 3, "\e[3;4H\e[s\e[H\e[u");

        Assert.AreEqual(2, screen.CursorRow);
        Assert.AreEqual(3, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_RestoreWithNothingSaved_GoesHomeInTheDefaultStyle()
    {
        AnsiScreen screen = Replay(6, 3, "\e[3;4H\e[1m\e8");

        Assert.AreEqual(0, screen.CursorRow);
        Assert.AreEqual(0, screen.CursorColumn);
        Assert.AreEqual(CellStyle.Default, screen.CurrentStyle);
    }

    [TestMethod]
    public void Write_IndexAndNextLine_MoveDown()
    {
        AnsiScreen screen = Replay(4, 3, "ab\eDc\eEd");

        Assert.AreEqual("ab  \n  c \nd   ", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_ReverseIndex_MovesUpThenScrollsDownAtTheTop()
    {
        AnsiScreen screen = Replay(3, 3, "a\r\nb\eM\eMc");

        Assert.AreEqual(" c \na  \nb  ", screen.Frame.ToString());
        Assert.AreEqual(0, screen.CursorRow);
    }

    [TestMethod]
    public void Write_EscapeSequenceWithIntermediate_IsSkipped()
    {
        AnsiScreen screen = Replay(4, 1, "a\e(Bb\e#8");

        Assert.AreEqual("ab  ", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_UnknownEscapeSequence_IsSkipped()
    {
        AnsiScreen screen = Replay(4, 1, "a\e=b\ecc");

        Assert.AreEqual("abc ", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_AlternateScreen_IsEnteredClearAndLeftWithTheCursorRestored()
    {
        AnsiScreen screen = Replay(4, 2, "ab\e[?1049hxy\e[2;1Hz");

        Assert.IsTrue(screen.IsAlternateScreenActive);
        Assert.AreSame(screen.AlternateFrame, screen.Frame);
        Assert.AreEqual("  xy\nz   ", screen.AlternateFrame.ToString());
        Assert.AreEqual("ab  \n    ", screen.PrimaryFrame.ToString());

        screen.Write("\e[?1049lc"u8);

        Assert.IsFalse(screen.IsAlternateScreenActive);
        Assert.AreEqual("abc \n    ", screen.PrimaryFrame.ToString());
        Assert.AreEqual("  xy\nz   ", screen.AlternateFrame.ToString());
    }

    [TestMethod]
    public void Write_AlternateScreenEnteredAgain_IsCleared()
    {
        AnsiScreen screen = Replay(4, 1, "\e[?1049hxy\e[?1049l\e[?1049h");

        Assert.AreEqual("    ", screen.AlternateFrame.RowText(0));
    }

    [TestMethod]
    public void Write_AlternateScreenEnteredTwice_KeepsItsContents()
    {
        AnsiScreen screen = Replay(4, 1, "\e[?1049hxy\e[?1049h\e[?1049l\e[?1049l");

        Assert.IsFalse(screen.IsAlternateScreenActive);
        Assert.AreEqual("xy  ", screen.AlternateFrame.RowText(0));
        Assert.AreEqual(0, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_LeavingTheAlternateScreenWhenNotOnIt_ChangesNothing()
    {
        AnsiScreen screen = Replay(4, 1, "ab\e[?1049l");

        Assert.AreEqual(2, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_SynchronizedOutput_IsTrackedAndChangesNothingOnScreen()
    {
        AnsiScreen screen = Replay(4, 1, "\e[?2026hab");

        Assert.IsTrue(screen.IsSynchronizedOutputActive);
        Assert.AreEqual("ab  ", screen.Frame.RowText(0));

        screen.Write("\e[?2026l"u8);

        Assert.IsFalse(screen.IsSynchronizedOutputActive);
    }

    [TestMethod]
    public void Write_CursorVisibility_IsTracked()
    {
        AnsiScreen screen = Replay(4, 1, "\e[?25l");

        Assert.IsFalse(screen.IsCursorVisible);

        screen.Write("\e[?25h"u8);

        Assert.IsTrue(screen.IsCursorVisible);
    }

    [TestMethod]
    public void Write_SeveralModesInOneSequence_SetsEach()
    {
        AnsiScreen screen = Replay(4, 1, "\e[?25;7;2026l");

        Assert.IsFalse(screen.IsCursorVisible);
        Assert.IsFalse(screen.IsAutoWrapEnabled);
        Assert.IsFalse(screen.IsSynchronizedOutputActive);
    }

    [TestMethod]
    [DataRow("\e[?1000h\e[?1002h\e[?1006h\e[?2004h")]
    [DataRow("\e[?1000l\e[?1002l\e[?1006l\e[?2004l")]
    [DataRow("\e[6n")]
    [DataRow("\e[?2004$p")]
    [DataRow("\e[4h\e[>4;1m\e[=1c\e[?1J")]
    [DataRow("\e[1 q\e[2:3m")]
    [DataRow("\e]0;title\a\e]8;;http://x\e\\\ePq#0\e\\\e_apc\e\\\e^pm\e\\\eXsos\e\\")]
    [DataRow("\e[?999h\e[?999l\e[Z")]
    public void Write_QueriesModesAndUnknownSequences_AreSkippedWhole(string sequences)
    {
        AnsiScreen screen = Replay(4, 2, "a" + sequences + "b");

        Assert.AreEqual("ab  \n    ", screen.Frame.ToString());
        Assert.AreEqual(CellStyle.Default, screen.CurrentStyle);
        Assert.IsTrue(screen.IsCursorVisible);
        Assert.IsTrue(screen.IsAutoWrapEnabled);
        Assert.IsFalse(screen.IsAlternateScreenActive);
    }

    [TestMethod]
    public void Write_ControlStringEndedByAnotherEscapeSequence_RunsThatSequence()
    {
        AnsiScreen screen = Replay(4, 2, "a\e]0;title\e[2;1Hb");

        Assert.AreEqual("a   \nb   ", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_ControlBytesInsideASequence_AreCarriedOut()
    {
        AnsiScreen screen = Replay(4, 2, "ab\e[\r1Cc");

        Assert.AreEqual("ac  \n    ", screen.Frame.ToString());
    }

    [TestMethod]
    public void Write_CancelInsideASequence_AbandonsIt()
    {
        AnsiScreen screen = Replay(8, 1, "a\e[1\u0018mb\e[\u001am\e(\u0018c\e]x\u001ad");

        Assert.AreEqual("ambmcd  ", screen.Frame.RowText(0));
        Assert.AreEqual(CellStyle.Default, screen.Frame[0, 3].Style);
    }

    [TestMethod]
    public void Write_TooLongSequence_IsSkippedWhole()
    {
        string longParameters = new('1', AnsiSequenceDecoder.MaximumSequenceLength + 1);
        string longIntermediates = new('(', AnsiSequenceDecoder.MaximumSequenceLength + 1);

        AnsiScreen screen = Replay(4, 1, "a\e[" + longParameters + "Cb\e" + longIntermediates + "Bc");

        Assert.AreEqual("abc ", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_HighBytesInsideSequences_AreIgnoredOrEndTheEscape()
    {
        AnsiScreen screen = new(new TerminalSize(4, 1));

        screen.Write([0x61, 0x1B, 0x5B, 0xC3, 0x31, 0x43, 0x62, 0x1B, 0xFF, 0x63]);

        Assert.AreEqual("a bc", screen.Frame.RowText(0));
    }

    [TestMethod]
    public void Write_SequenceSplitAcrossWrites_IsPutBackTogether()
    {
        AnsiScreen screen = new(new TerminalSize(6, 2));

        screen.Write("\e["u8);
        screen.Write("2;"u8);
        screen.Write("3Hx"u8);

        Assert.AreEqual("x", screen.Frame[1, 2].Grapheme);
    }
}
