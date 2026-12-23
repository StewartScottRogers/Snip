using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Render.Borders.Labels;

/// <summary>
/// Labels with colour codes and tabs drawn by <see cref="FzfBorderPainter"/>, compared with what fzf 0.76.0 drew
/// (<see cref="FzfBorderLabelCaptures"/>) replayed through <see cref="AnsiScreen"/>: every cell of the border's top and
/// bottom lines, its grapheme, width and style.
/// </summary>
[TestClass]
public sealed class FzfBorderLabelMeasuredTests
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    private static readonly TerminalSize Screen = new(20, 6);

    [TestMethod]
    public void Paint_ColouredLabelWithATab_MatchesFzfScreen() =>
        AssertBorderLinesMatch(FzfBorderLabelCaptures.ColourAndTab, "--border-label=\u001b[31mRED\u001b[0m\tX");

    [TestMethod]
    public void Paint_ColouredLabelWiderThanTheBorder_MatchesFzfScreen() =>
        AssertBorderLinesMatch(FzfBorderLabelCaptures.ColouredWiderThanBorder, "--border-label=\u001b[1;32mABCDEFGHIJ\u001b[0;44mKLMNOPQRSTUVWXYZ\u001b[0m");

    [TestMethod]
    public void Paint_LabelWithTabsAtTabstopFour_MatchesFzfScreen() =>
        AssertBorderLinesMatch(FzfBorderLabelCaptures.TabsAtTabstopFour, "--tabstop=4", "--border-label=A\tBC\tD");

    [TestMethod]
    public void Paint_ColouredLabelWiderThanTheBorderFromAColumn_MatchesFzfScreen() =>
        AssertBorderLinesMatch(FzfBorderLabelCaptures.ColouredWiderThanBorderFromColumnFive, "--border-label-pos=5", "--border-label=\u001b[32m" + Alphabet);

    [TestMethod]
    public void Paint_ColouredLabelUnderNoColor_MatchesFzfScreen() =>
        AssertBorderLinesMatch(FzfBorderLabelCaptures.ColourAndTabWithoutColor, "--no-color", "--border-label=\u001b[1;31mRED\u001b[0m\tX");

    [TestMethod]
    public void Paint_LabelWithOnlyAResetWiderThanTheBorder_MatchesFzfScreen() =>
        AssertBorderLinesMatch(FzfBorderLabelCaptures.ResetOnlyWiderThanBorder, "--border-label=\u001b[0m" + Alphabet);

    private static void AssertBorderLinesMatch(ReadOnlySpan<byte> capture, params string[] arguments)
    {
        AnsiScreen terminal = new(Screen);
        terminal.Write(capture);
        ScreenFrame measured = terminal.Frame;
        ScreenFrame painted = Painted(FzfStylesMeasured.OptionsOf(["--border", .. arguments]));
        foreach (int row in new[] { 0, Screen.Rows - 1 })
        {
            for (int column = 0; column < Screen.Columns; column++)
            {
                Assert.AreEqual(measured[row, column], painted[row, column], $"row {row}, column {column}\nfzf:\n{measured}\nsnip:\n{painted}");
            }
        }
    }

    private static ScreenFrame Painted(FzfOptions options)
    {
        FzfStyles styles = FzfStyles.From(options, _ => null, TerminalColourDepth.Extended256);
        FzfListSettings list = FzfListSettings.From(options, _ => null);
        FzfBorderLabel label = new(
            options.InteractiveSettings["border-label"]!,
            FzfLabelPosition.Parse(options.InteractiveSettings.GetValueOrDefault("border-label-pos")),
            styles.BorderLabel,
            list.Ellipsis)
        {
            Tabstop = list.Tabstop,
            Colored = list.Colored,
        };
        ScreenFrame frame = new(Screen);
        FzfBorderPainter.Paint(frame, new FzfRectangle(0, 0, Screen.Columns, Screen.Rows), new FzfBorder(FzfBorderStyle.Rounded, true, styles.Border, label));
        return frame;
    }
}
