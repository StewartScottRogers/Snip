namespace Snip.Gdu.Tui.Screen;

[TestClass]
public sealed class ScreenWriterTests
{
    private static readonly CellStyle Bar = new(TerminalColour.Rgb(0x000000), TerminalColour.Rgb(0x2479D0));

    [TestMethod]
    public void Render_FirstFrame_ClearsAndDrawsWhatIsNotBlank() =>
        Assert.AreEqual("\e[0m\e[2J\e[1;2H\e[0mab", new ScreenWriter(ColourDepth.TrueColour).Render(Frame(" ab", default)));

    [TestMethod]
    public void Render_LaterFrame_DrawsOnlyTheChanges()
    {
        ScreenWriter writer = new(ColourDepth.TrueColour);
        writer.Render(Frame("abcd", default));

        string changes = writer.Render(Frame("aXcY", default));

        Assert.AreEqual("\e[1;2H\e[0mX\e[1;4HY", changes);
        Assert.AreEqual(string.Empty, writer.Render(Frame("aXcY", default)));
    }

    [TestMethod]
    [DataRow(5, 1)]
    [DataRow(4, 2)]
    public void Render_AnotherSize_DrawsTheWholeFrame(int columns, int rows)
    {
        ScreenWriter writer = new(ColourDepth.TrueColour);
        writer.Render(Frame("abcd", default));
        ScreenBuffer resized = new(columns, rows);
        resized.Put(0, 0, new StyledText().Append("abcd", default), 4);

        Assert.AreEqual("\e[0m\e[2J\e[1;1H\e[0mabcd", writer.Render(resized));
    }

    [TestMethod]
    public void Render_AWideCharacter_MovesOnTwoColumns() =>
        Assert.AreEqual("\e[0m\e[2J\e[1;1H\e[0m界b", new ScreenWriter(ColourDepth.TrueColour).Render(Frame("界b", default)));

    [TestMethod]
    public void Render_Colours_AreWrittenAsTheTerminalCanShowThem()
    {
        Assert.AreEqual("\e[0;38;2;0;0;0;48;2;36;121;208m", StyleOf(ColourDepth.TrueColour, Bar));
        Assert.AreEqual("\e[0;30;48;5;32m", StyleOf(ColourDepth.Palette256, Bar));
        Assert.AreEqual("\e[0;7m", StyleOf(ColourDepth.None, Bar));
    }

    [TestMethod]
    public void Render_PaletteColours_UseTheShortCodes()
    {
        CellStyle selected = new(TerminalColour.Palette(15), TerminalColour.Palette(2), IsBold: true);

        Assert.AreEqual("\e[0;1;97;42m", StyleOf(ColourDepth.TrueColour, selected));
        Assert.AreEqual("\e[0;1m", StyleOf(ColourDepth.None, selected));
        Assert.AreEqual("\e[0m", StyleOf(ColourDepth.None, default));
    }

    [TestMethod]
    public void Render_TheSameColourTwice_IsMatchedOnce()
    {
        ScreenWriter writer = new(ColourDepth.Palette256);
        writer.Render(Frame("ab", Bar));

        Assert.Contains("\e[0;30;48;5;32m", writer.Render(Frame("ba", Bar)));
    }

    private static ScreenBuffer Frame(string text, CellStyle style, (int Row, int Column)? cursor = null)
    {
        ScreenBuffer frame = new(4, 1) { Cursor = cursor };
        frame.Put(0, 0, new StyledText().Append(text, style), 4);
        return frame;
    }

    private static string StyleOf(ColourDepth depth, CellStyle style)
    {
        string written = new ScreenWriter(depth).Render(Frame("x", style));
        return written["\e[0m\e[2J\e[1;1H".Length..^1];
    }

    [TestMethod]
    public void Render_ACursor_IsShownPutBackAndHidden()
    {
        ScreenWriter writer = new(ColourDepth.TrueColour);
        writer.Render(Frame("ab", default));

        string shown = writer.Render(Frame("ab", default, (0, 2)));
        string same = writer.Render(Frame("ab", default, (0, 2)));
        string moved = writer.Render(Frame("ab", default, (0, 1)));
        string drawn = writer.Render(Frame("Xb", default, (0, 1)));
        string hidden = writer.Render(Frame("Xb", default));

        Assert.AreEqual("\e[1;3H\e[?25h", shown);
        Assert.AreEqual(string.Empty, same);
        Assert.AreEqual("\e[1;2H\e[?25h", moved);
        Assert.AreEqual("\e[1;1H\e[0mX\e[1;2H\e[?25h", drawn);
        Assert.AreEqual("\e[?25l", hidden);
    }
}
