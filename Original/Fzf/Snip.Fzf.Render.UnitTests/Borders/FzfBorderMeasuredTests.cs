using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;
using static Snip.Fzf.Render.Theme.FzfStylesMeasured;

namespace Snip.Fzf.Render.Borders;

/// <summary>
/// Borders, labels, margins and paddings drawn by <see cref="FzfBorderPainter"/> and placed by <see cref="FzfInsets"/>,
/// compared cell by cell with what fzf 0.76.0 drew (<see cref="FzfBorderCaptures"/>) replayed through
/// <see cref="AnsiScreen"/>. Every cell outside the content rectangle is compared: its grapheme and width, and its
/// style when it is not a space (fzf's list redraws the space beside the right side in its own style).
/// </summary>
[TestClass]
public sealed class FzfBorderMeasuredTests
{
    [TestMethod]
    public void Paint_RoundedBorderWithCentredLabel_MatchesFzfScreen()
    {
        TerminalSize screen = new(20, 6);

        (ScreenFrame painted, FzfRectangle content) = PaintAsFzf(screen, "--border=rounded", "--border-label=LBL");

        AssertOutsideContentMatches(Replayed(screen, FzfBorderCaptures.RoundedWithLabel), painted, content);
        Assert.AreEqual(new FzfRectangle(1, 2, 16, 4), content);
    }

    [TestMethod]
    public void Paint_FourMarginsAndPaddings_MatchesFzfScreen()
    {
        TerminalSize screen = new(30, 12);

        (ScreenFrame painted, FzfRectangle content) = PaintAsFzf(screen, "--border", "--margin=1,2,3,4", "--padding=1,2,0,3");

        AssertOutsideContentMatches(Replayed(screen, FzfBorderCaptures.MarginAndPadding), painted, content);
        Assert.AreEqual(new FzfRectangle(3, 9, 15, 5), content);
    }

    [TestMethod]
    public void Paint_LabelWiderThanBorderFromAColumn_MatchesFzfScreen()
    {
        TerminalSize screen = new(20, 6);

        (ScreenFrame painted, FzfRectangle content) = PaintAsFzf(screen, "--border", "--border-label=ABCDEFGHIJKLMNOPQRSTUVWXYZ", "--border-label-pos=5");

        AssertOutsideContentMatches(Replayed(screen, FzfBorderCaptures.WideLabelFromColumnFive), painted, content);
    }

    [TestMethod]
    public void Paint_PercentMarginAndPaddingShrunkToFit_MatchesFzfScreen()
    {
        TerminalSize screen = new(30, 12);

        (ScreenFrame painted, FzfRectangle content) = PaintAsFzf(screen, "--border", "--margin=10%,15%", "--padding=25%");

        AssertOutsideContentMatches(Replayed(screen, FzfBorderCaptures.PercentMarginAndPadding), painted, content);
        Assert.AreEqual(new FzfRectangle(3, 13, 4, 6), content);
    }

    private static (ScreenFrame Frame, FzfRectangle Content) PaintAsFzf(TerminalSize screen, params string[] arguments)
    {
        FzfOptions options = OptionsOf(arguments);
        FzfSizes sizes = FzfSizes.From(options);
        FzfBorderStyle style = FzfBorderStyles.From(options, FzfBorderStyles.UnixDefault).Border;
        FzfInsets insets = FzfInsets.From(screen, style, sizes.Margin, sizes.Padding);
        FzfBorderLabel label = new(
            options.InteractiveSettings.GetValueOrDefault("border-label") ?? string.Empty,
            FzfLabelPosition.Parse(options.InteractiveSettings.GetValueOrDefault("border-label-pos")),
            Dark256.BorderLabel,
            FzfBorderLabel.DefaultEllipsis);
        ScreenFrame frame = new(screen);
        FzfBorderPainter.Paint(frame, insets.BorderRectangle, new FzfBorder(style, true, Dark256.Border, label));
        return (frame, insets.ContentRectangle);
    }

    private static ScreenFrame Replayed(TerminalSize screen, ReadOnlySpan<byte> bytes)
    {
        AnsiScreen terminal = new(screen);
        terminal.Write(bytes);
        return terminal.Frame;
    }

    private static void AssertOutsideContentMatches(ScreenFrame measured, ScreenFrame painted, FzfRectangle content)
    {
        for (int row = 0; row < measured.Size.Rows; row++)
        {
            for (int column = 0; column < measured.Size.Columns; column++)
            {
                bool inContent = row >= content.Top && row < content.Top + content.Height && column >= content.Left && column < content.Left + content.Width;
                if (!inContent)
                {
                    AssertCellMatches(measured[row, column], painted[row, column], $"row {row}, column {column}\nfzf:\n{measured}\nsnip:\n{painted}");
                }
            }
        }
    }

    private static void AssertCellMatches(ScreenCell measured, ScreenCell painted, string where)
    {
        Assert.AreEqual(measured.Grapheme, painted.Grapheme, where);
        Assert.AreEqual(measured.Width, painted.Width, where);
        if (measured.Grapheme != " ")
        {
            Assert.AreEqual(measured.Style, painted.Style, where);
        }
    }
}
