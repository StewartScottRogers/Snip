using Snip.Fzf.Render.Borders;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// <see cref="FzfPreviewPainter"/> against the previews fzf 0.76.0 drew on a pseudo-terminal (<see cref="FzfPreviewCaptures"/>),
/// replayed through <see cref="AnsiScreen"/> and compared cell by cell over the preview's rectangle: grapheme, width and style.
/// </summary>
[TestClass]
public sealed class FzfPreviewPainterMeasuredTests
{
    [TestMethod]
    public void Paint_AnsiColours_MatchesFzf() => AssertMatches(FzfPreviewCaptures.Ansi, 10, FzfPreviewCaptures.AnsiLines);

    [TestMethod]
    public void Paint_WrappedLine_MatchesFzf() =>
        AssertMatches(FzfPreviewCaptures.Wrapped, 8, FzfPreviewCaptures.LongLines, "--preview-window=wrap");

    [TestMethod]
    public void Paint_HeaderLinesAndOffsetFromField_MatchesFzf() =>
        AssertMatches(FzfPreviewCaptures.HeaderAndFieldOffset, 8, FzfPreviewCaptures.LongLines, "--preview-window=~2,+{2}+2");

    [TestMethod]
    public void Paint_CarriageReturns_MatchesFzf() =>
        AssertMatches(FzfPreviewCaptures.CarriageReturns, 8, FzfPreviewCaptures.CarriageReturnLines, "--preview-window=wrap");

    private static void AssertMatches(ReadOnlySpan<byte> capture, int rows, string[] lines, params string[] arguments)
    {
        PreviewPainting painting = new(rows, arguments);
        painting.Paint(lines);
        AnsiScreen screen = new(painting.Frame.Size);
        screen.Write(capture);
        ScreenFrame measured = screen.AlternateFrame;
        FzfRectangle window = painting.Section.Window;
        for (int row = window.Top; row < window.Top + window.Height; row++)
        {
            for (int column = window.Left; column < window.Left + window.Width; column++)
            {
                Assert.AreEqual(measured[row, column], painting.Frame[row, column], $"row {row} column {column}\nfzf:\n{measured}\nsnip:\n{painting.Frame}");
            }
        }
    }
}
