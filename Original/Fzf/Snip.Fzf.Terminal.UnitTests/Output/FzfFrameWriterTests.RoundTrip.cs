using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Output;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Terminal.UnitTests.Output;

/// <summary>FzfFrameWriter: colours at each depth, and generated frames replayed through AnsiScreen.</summary>
public sealed partial class FzfFrameWriterTests
{
    private const int GeneratedFrames = 10;
    private static readonly string[] Graphemes = ["a", "b", "x", "Z", "-", "▌", "e\u0301", "中", "日", " "];

    [TestMethod]
    [DataRow(TerminalColourDepth.Basic16)]
    [DataRow(TerminalColourDepth.Extended256)]
    [DataRow(TerminalColourDepth.TrueColour)]
    public void Render_ColouredCells_WritesEachColourInItsForm(TerminalColourDepth depth)
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(new TerminalSize(4, 1), depth);
        ScreenFrame coloured = ColouredFrame();

        byte[] bytes = writer.Render(coloured, cursorAfter: null);

        Assert.AreEqual(
            BeginFrame + ClearAlternateScreen + "\u001b[0;1;31mr\u001b[0;91;44mg\u001b[0;38;5;110mx\u001b[0;38;2;1;2;3;48;5;236my" + EndFrame,
            Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual(coloured, screen.Frame);
    }

    [TestMethod]
    public void Render_NoColourDepth_KeepsTheAttributesAndDropsTheColours()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(new TerminalSize(4, 1), TerminalColourDepth.None);

        byte[] bytes = writer.Render(ColouredFrame(), cursorAfter: null);

        Assert.AreEqual(BeginFrame + ClearAlternateScreen + "\u001b[0;1mr\u001b[0mgxy" + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual(WithoutColours(ColouredFrame()), screen.Frame);
    }

    [TestMethod]
    [DataRow(true, 351)]
    [DataRow(false, 352)]
    public void Render_GeneratedFrames_AnsiScreenShowsEachFrame(bool alternateScreen, int seed)
    {
        TerminalSize size = new(12, 5);
        FzfFrameWriter writer = new(TerminalColourDepth.TrueColour);
        AnsiScreen screen = new(size);
        if (alternateScreen)
        {
            screen.Write(writer.EnterAlternateScreen());
        }

        Random random = new(seed);
        ScreenFrame frame = new(size);
        for (int index = 0; index < GeneratedFrames; index++)
        {
            Mutate(frame, random, changes: index == 0 ? 40 : random.Next(1, 8));
            FrameCursor? cursor = random.Next(4) == 0 ? null : new FrameCursor(random.Next(size.Rows), random.Next(size.Columns));

            screen.Write(writer.Render(frame, cursor));

            Assert.AreEqual(frame, screen.Frame, $"frame {index}:\n{frame}\nscreen:\n{screen.Frame}");
            Assert.AreEqual(cursor is not null, screen.IsCursorVisible, $"frame {index}");
            Assert.IsTrue(cursor is null || (cursor.Value.Row, cursor.Value.Column) == (screen.CursorRow, screen.CursorColumn), $"frame {index}");
            Assert.IsTrue(screen.IsAutoWrapEnabled);
            Assert.IsFalse(screen.IsSynchronizedOutputActive);
        }
    }

    [TestMethod]
    public void Render_GeneratedFramesWithNoColour_AnsiScreenShowsEachFrameWithoutColours()
    {
        TerminalSize size = new(12, 5);
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(size, TerminalColourDepth.None);
        Random random = new(353);
        ScreenFrame frame = new(size);
        for (int index = 0; index < GeneratedFrames; index++)
        {
            Mutate(frame, random, changes: index == 0 ? 40 : random.Next(1, 8));

            screen.Write(writer.Render(frame, cursorAfter: null));

            Assert.AreEqual(WithoutColours(frame), screen.Frame, $"frame {index}");
        }
    }

    private static ScreenFrame ColouredFrame()
    {
        ScreenFrame frame = new(new TerminalSize(4, 1));
        frame.Put(0, 0, new ScreenCell("r", 1, new CellStyle(TerminalColour.FromAnsi(1), TerminalColour.Default, CellAttributes.Bold)));
        frame.Put(0, 1, new ScreenCell("g", 1, new CellStyle(TerminalColour.FromAnsi(9), TerminalColour.FromAnsi(4), CellAttributes.None)));
        frame.Put(0, 2, new ScreenCell("x", 1, new CellStyle(TerminalColour.FromAnsi(110), TerminalColour.Default, CellAttributes.None)));
        frame.Put(0, 3, new ScreenCell("y", 1, new CellStyle(TerminalColour.FromRgb(1, 2, 3), TerminalColour.FromAnsi(236), CellAttributes.None)));
        return frame;
    }

    private static ScreenFrame WithoutColours(ScreenFrame frame)
    {
        ScreenFrame plain = new(frame.Size);
        for (int row = 0; row < frame.Size.Rows; row++)
        {
            for (int column = 0; column < frame.Size.Columns; column++)
            {
                ScreenCell cell = frame[row, column];
                plain.Put(row, column, cell.Width == 0 ? cell : new ScreenCell(cell.Grapheme, cell.Width, new CellStyle(TerminalColour.Default, TerminalColour.Default, cell.Style.Attributes)));
            }
        }

        return plain;
    }

    /// <summary>Changes a frame as the finder might: new cells, restyled cells, and rows cut short.</summary>
    private static void Mutate(ScreenFrame frame, Random random, int changes)
    {
        for (int change = 0; change < changes; change++)
        {
            int row = random.Next(frame.Size.Rows);
            int column = random.Next(frame.Size.Columns);
            if (random.Next(5) == 0)
            {
                for (int erased = column; erased < frame.Size.Columns; erased++)
                {
                    PutKeepingWideCellsWhole(frame, row, erased, ScreenCell.Blank);
                }
            }
            else
            {
                PutKeepingWideCellsWhole(frame, row, column, RandomCell(random, fitsTwoColumns: column + 1 < frame.Size.Columns));
            }
        }
    }

    /// <summary>Puts a cell as a terminal would: a wide cell it cuts in half is blanked, so the frame stays one a terminal can show.</summary>
    private static void PutKeepingWideCellsWhole(ScreenFrame frame, int row, int column, ScreenCell cell)
    {
        int lastColumn = column + cell.Width - 1;
        if (frame[row, column].Width == 0)
        {
            frame.Put(row, column - 1, ScreenCell.Blank);
        }

        if (frame[row, lastColumn].Width == 2)
        {
            frame.Put(row, lastColumn + 1, ScreenCell.Blank);
        }

        frame.Put(row, column, cell);
    }

    private static ScreenCell RandomCell(Random random, bool fitsTwoColumns)
    {
        string grapheme = Graphemes[random.Next(Graphemes.Length)];
        int width = grapheme is "中" or "日" ? 2 : 1;
        if (width > 1 && !fitsTwoColumns)
        {
            (grapheme, width) = ("w", 1);
        }

        CellStyle style = random.Next(3) == 0
            ? CellStyle.Default
            : new CellStyle(RandomColour(random), RandomColour(random), (CellAttributes)random.Next(128));
        return new ScreenCell(grapheme, width, style);
    }

    private static TerminalColour RandomColour(Random random) => random.Next(3) switch
    {
        0 => TerminalColour.Default,
        1 => TerminalColour.FromAnsi((byte)random.Next(256)),
        _ => TerminalColour.FromRgb((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256)),
    };
}
