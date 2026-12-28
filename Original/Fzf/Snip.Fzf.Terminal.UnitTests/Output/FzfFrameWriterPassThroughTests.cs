using System.Text;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Output;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Terminal.UnitTests.Output;

/// <summary>FzfFrameWriter on a frame's pass-throughs: when they are written, where, and which cells are drawn again with them.</summary>
[TestClass]
public sealed class FzfFrameWriterPassThroughTests
{
    private const string Sequence = "\u001bPq~\u001b\\";

    private static readonly TerminalSize Size = new(6, 3);
    private static readonly ScreenArea Area = new(1, 2, 2, 3);

    [TestMethod]
    public void Render_ANewPassThrough_DrawsItsAreaAgainAndWritesItAtItsCell()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = Start();
        screen.Write(writer.Render(Frame(), null));

        byte[] bytes = writer.Render(Frame(new ScreenPassThrough(1, 2, Sequence, Area, 1)), null);

        string written = Encoding.UTF8.GetString(bytes);
        StringAssert.Contains(written, "\u001b7" + Sequence + "\u001b8");
        screen.Write(bytes.AsSpan(0, written.IndexOf("\u001b7", StringComparison.Ordinal)));
        Assert.AreEqual((1, 2), (screen.CursorRow, screen.CursorColumn));
    }

    [TestMethod]
    public void Render_TheSamePassThroughAgain_WritesNothingOfIt()
    {
        (FzfFrameWriter writer, _) = Start();
        ScreenPassThrough passThrough = new(1, 2, Sequence, Area, 1);
        writer.Render(Frame(passThrough), null);

        byte[] bytes = writer.Render(Frame(passThrough), null);

        Assert.AreEqual("\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?7h\u001b[?2026l", Encoding.UTF8.GetString(bytes));
    }

    [TestMethod]
    public void Render_APassThroughGone_DrawsItsBlankCellsAgain()
    {
        (FzfFrameWriter writer, _) = Start();
        writer.Render(Frame(new ScreenPassThrough(1, 2, Sequence, Area, 1)), null);

        string written = Encoding.UTF8.GetString(writer.Render(Frame(), null));

        // Both rows of the area end blank, so each is erased from the area's first column, where the cursor was left.
        Assert.AreEqual("\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[0m\u001b[K\u001b[1B\u001b[K\u001b[?7h\u001b[?2026l", written);
    }

    [TestMethod]
    public void Render_TextAfterTheArea_IsDrawnFromTheAreaToTheText()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = Start();
        ScreenFrame first = Frame(new ScreenPassThrough(1, 2, Sequence, Area, 1));
        first.Put(1, 5, new ScreenCell("|", 1, CellStyle.Default));
        screen.Write(writer.Render(first, null));
        ScreenFrame second = Frame(new ScreenPassThrough(1, 2, Sequence, Area, 2));
        second.Put(1, 5, new ScreenCell("|", 1, CellStyle.Default));

        string written = Encoding.UTF8.GetString(writer.Render(second, null));

        StringAssert.Contains(written, "\u001b[0m   \u001b[1B");
        StringAssert.Contains(written, "\u001b7" + Sequence + "\u001b8");
    }

    [TestMethod]
    public void AddPassThrough_OutsideTheFrame_Throws()
    {
        ScreenFrame frame = new(Size);

        Assert.ThrowsExactly<ArgumentNullException>(() => frame.AddPassThrough(null!));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => frame.AddPassThrough(new ScreenPassThrough(3, 0, Sequence, Area, 0)));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => frame.AddPassThrough(new ScreenPassThrough(0, 0, Sequence, new ScreenArea(1, 2, 3, 3), 0)));
        Assert.IsEmpty(frame.PassThroughs);
    }

    [TestMethod]
    public void Equals_FramesWithOtherPassThroughs_AreNotEqual()
    {
        ScreenPassThrough passThrough = new(1, 2, Sequence, Area, 1);

        Assert.AreNotEqual(Frame(), Frame(passThrough));
        Assert.AreEqual(Frame(passThrough), Frame(passThrough));
    }

    private static (FzfFrameWriter Writer, AnsiScreen Screen) Start()
    {
        FzfFrameWriter writer = new(TerminalColourDepth.Extended256);
        AnsiScreen screen = new(Size);
        screen.Write(writer.EnterAlternateScreen());
        return (writer, screen);
    }

    private static ScreenFrame Frame(params ScreenPassThrough[] passThroughs)
    {
        ScreenFrame frame = new(Size);
        foreach (ScreenPassThrough passThrough in passThroughs)
        {
            frame.AddPassThrough(passThrough);
        }

        return frame;
    }
}
