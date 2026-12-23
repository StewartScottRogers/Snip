using Snip.Fzf.Options;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Render.List;

/// <summary>
/// A list without wrapping, gaps, frozen fields or a scroll bar against the rows fzf 0.76.0 drew on a pseudo-terminal (<see cref="FzfListCaptures"/>),
/// replayed through <see cref="AnsiScreen"/> and compared cell by cell: grapheme, width and style.
/// </summary>
[TestClass]
public sealed class FzfPlainListMeasuredTests
{
    private const int ListRows = FzfListCaptures.Rows - 2;
    private const string LongLine = "a very long line of text that goes on and on and on until zebra appears near the end of it all";

    [TestMethod]
    public void Paint_MultiWithMarkedCurrentLineAndWideCharactersCutLeft_MatchesFzf()
    {
        string japanese = "日本語の文字列が右端で切れる行 zebra";
        FzfListView view = new(
            [
                new FzfListItem("zebra at the start") { MatchPositions = [0, 1, 2], IsSelected = true },
                new FzfListItem(japanese) { MatchPositions = [16, 17, 18] },
                new FzfListItem("the zebra in the middle") { MatchPositions = [4, 5, 6] },
            ],
            0)
        { ScrollbarColumns = 1 };

        ScreenFrame painted = Paint(view, "--multi");

        AssertListMatches(FzfListCaptures.Multi, painted);
    }

    [TestMethod]
    public void Paint_AnsiReverseListWithSignsTabsAndScrolledLine_MatchesFzf()
    {
        int zebra = LongLine.IndexOf("zebra", StringComparison.Ordinal);
        FzfListView view = new(
            [
                new FzfListItem("a\tb\tzebra") { MatchPositions = [4, 5, 6], IsSelected = true },
                FzfListItem.FromAnsi("\u001b[32mgreen zebra\u001b[0m") with { MatchPositions = [6, 7, 8] },
                FzfListItem.FromAnsi("short \u001b[31mred\u001b[0m zebra") with { MatchPositions = [10, 11, 12] },
                new FzfListItem(LongLine) { MatchPositions = [zebra, zebra + 1, zebra + 2] },
            ],
            1)
        { ScrollbarColumns = 1 };

        ScreenFrame painted = Paint(view, "--multi", "--ansi", "--pointer=→", "--marker=+", "--layout=reverse-list", "--tabstop=4");

        AssertListMatches(FzfListCaptures.Ansi, painted);
    }

    private static ScreenFrame Paint(FzfListView view, params string[] arguments)
    {
        FzfOptions options = FzfStylesMeasured.OptionsOf(arguments);
        FzfListSettings settings = FzfListSettings.From(options, _ => null);
        FzfStyles styles = FzfStyles.From(options, _ => null, TerminalColourDepth.Extended256);
        ScreenFrame frame = new(new TerminalSize(FzfListCaptures.Columns, FzfListCaptures.Rows));
        ListPainting.PaintInto(frame, new FzfListArea(0, 0, ListRows, FzfListCaptures.Columns), view, settings, styles);
        return frame;
    }

    private static void AssertListMatches(ReadOnlySpan<byte> capture, ScreenFrame painted)
    {
        AnsiScreen screen = new(new TerminalSize(FzfListCaptures.Columns, FzfListCaptures.Rows));
        screen.Write(capture);
        ScreenFrame measured = screen.AlternateFrame;
        for (int row = 0; row < ListRows; row++)
        {
            for (int column = 0; column < FzfListCaptures.Columns - 1; column++)
            {
                Assert.AreEqual(measured[row, column], painted[row, column], $"row {row} column {column}\nfzf:\n{measured}\nsnip:\n{painted}");
            }
        }
    }
}
