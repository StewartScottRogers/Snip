using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Render.Sections.Inline;

/// <summary>
/// A stacked inline header, header lines and footer against what fzf 0.76.0 drew (<see cref="FzfInlineSectionCaptures"/>)
/// replayed through <see cref="AnsiScreen"/>: every cell (grapheme, width and style) of the list's border window except the list.
/// </summary>
[TestClass]
public sealed class FzfInlineSectionMeasuredTests
{
    private static readonly string[] Options =
    [
        "--color=header-bg:1,header-border:2,footer-bg:3,footer-border:4,header-label:7,footer-label:8,list-label:9", "--list-border", "--list-label=LL",
        "--header=H1\nH2", "--header-border=inline", "--header-label=HL", "--header-lines=2", "--header-lines-border=inline", "--footer=F", "--footer-border=inline",
        "--footer-label=FL", "--footer-label-pos=-3",
    ];

    [TestMethod]
    public void Paint_StackedInlineSectionsInTheDefaultLayout_MatchesFzf() => AssertMatches(FzfInlineSectionCaptures.DefaultLayout, Options);

    [TestMethod]
    public void Paint_StackedInlineSectionsInTheReverseLayout_MatchesFzf() =>
        AssertMatches(FzfInlineSectionCaptures.ReverseLayout, ["--layout=reverse", "--list-label-pos=3:bottom", .. Options]);

    private static void AssertMatches(ReadOnlySpan<byte> capture, string[] options)
    {
        SectionPainting painting = new(30, 14, options) { HeaderLines = [new FzfListItem("item01"), new FzfListItem("item02")] };
        FzfScreenLayout layout = painting.Layout;
        ScreenFrame painted = painting.Paint().Frame;
        AnsiScreen screen = new(painted.Size);
        screen.Write(capture);

        FzfRectangle window = layout.List.Window;
        for (int row = window.Top; row < window.Top + window.Height; row++)
        {
            for (int column = window.Left; column < window.Left + window.Width; column++)
            {
                if (!Holds(layout.List.Content, row, column))
                {
                    Assert.AreEqual(screen.Frame[row, column], painted[row, column], $"row {row} column {column}\nfzf:\n{screen.Frame}\nsnip:\n{painted}");
                }
            }
        }
    }

    private static bool Holds(FzfRectangle rectangle, int row, int column) =>
        row >= rectangle.Top && row < rectangle.Top + rectangle.Height && column >= rectangle.Left && column < rectangle.Left + rectangle.Width;
}
