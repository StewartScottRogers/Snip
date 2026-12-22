using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Output;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// The input, info line, header and footer, with their borders and labels, against what fzf 0.76.0 drew
/// (<see cref="FzfSectionCaptures"/>) replayed through <see cref="AnsiScreen"/>: every cell of the sections (grapheme,
/// width and style) and the cursor.
/// </summary>
[TestClass]
public sealed class FzfSectionMeasuredTests
{
    [TestMethod]
    public void Paint_BorderedSectionsWithLabelsColoursAndHeaderLines_MatchesFzf()
    {
        SectionPainting painting = new(
            40, 20, "--multi", "--info=inline-right", "--input-border", "--input-label=IL", "--header=\u001b[31mred\nstill\u001b[0m plain", "--header-lines=2",
            "--header-border", "--header-label=HL", "--footer=F1\nF2", "--footer-border", "--footer-label=FL", "--footer-label-pos=-3:bottom")
        {
            Input = new FzfInputView("item", 4),
            Info = new FzfInfoView(28, 28) { MultiLimit = int.MaxValue },
            HeaderLines = [new FzfListItem("item01"), new FzfListItem("item02")],
        };
        FzfScreenLayout layout = painting.Layout;

        AssertMatches(FzfSectionCaptures.Bordered, painting, [layout.Input!.Window, layout.Header!.Window, layout.Footer!.Window]);
    }

    [TestMethod]
    public void Paint_SectionsInsideTheListWithOverLongQueryAndHeader_MatchesFzf()
    {
        const string Query = "abcdefghijklmnopqrstuvwxyz0123456789";
        SectionPainting painting = new(30, 12, "--layout=reverse", "--header=a header that is much too long to fit", "--footer=F1\nF2")
        {
            Input = new FzfInputView(Query, Query.Length),
            Info = new FzfInfoView(0, 30),
        };
        FzfScreenLayout layout = painting.Layout;
        FzfRectangle inputAndHeader = layout.List.Content with { Height = layout.InputLinesInList + layout.HeaderLinesInList };

        AssertMatches(FzfSectionCaptures.InsideTheList, painting, [inputAndHeader, layout.Footer!.Window]);
    }

    private static void AssertMatches(ReadOnlySpan<byte> capture, SectionPainting painting, FzfRectangle[] sections)
    {
        (ScreenFrame painted, FzfPaintedInput input) = painting.Paint();
        AnsiScreen screen = new(painted.Size);
        screen.Write(capture);
        ScreenFrame measured = screen.Frame;

        foreach (FzfRectangle section in sections)
        {
            for (int row = section.Top; row < section.Top + section.Height; row++)
            {
                for (int column = section.Left; column < section.Left + section.Width; column++)
                {
                    Assert.AreEqual(measured[row, column], painted[row, column], $"row {row} column {column}\nfzf:\n{measured}\nsnip:\n{painted}");
                }
            }
        }

        Assert.AreEqual(new FrameCursor(screen.CursorRow, screen.CursorColumn), input.Cursor);
    }
}
