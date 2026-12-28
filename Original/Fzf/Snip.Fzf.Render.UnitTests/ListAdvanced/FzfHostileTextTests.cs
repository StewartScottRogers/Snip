using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>Results made to be slow or to reach the terminal: each takes minutes when time grows with the square of its length.</summary>
[TestClass]
public sealed class FzfHostileTextTests
{
    private const int Columns = 40;
    private const int Rows = 10;

    // The minute is of processor time, which a busy computer does not stretch as it does the time on the clock: the longest row's 5 seconds
    // passed a minute on a saturated one. The test runs beside no other, so the process's time is its own. The timeout ends a hang.
    [TestMethod]
    [DoNotParallelize]
    [Timeout(300_000)]
    [DataRow("", "\e[31mx\e[44m\e[K", 500_000, "--wrap")]
    [DataRow("\e[", "1;", 1_000_000, "--read0")]
    [DataRow("", "\e[31m\r", 150_000, "--read0")]
    [DataRow("", "\e[44mx\e[K\n", 100_000, "--no-multi-line")]
    public void Paint_HugeResult_TakesTimeInLineWithItsLength(string start, string repeated, int count, string option)
    {
        string text = start + string.Concat(Enumerable.Repeat(repeated, count));
        TimeSpan before = Environment.CpuUsage.TotalTime;

        ScreenFrame frame = Paint(text, "--read0", option);

        Assert.IsLessThan(TimeSpan.FromMinutes(1), Environment.CpuUsage.TotalTime - before);
        Assert.AreEqual("▌ first", frame.RowText(Rows - 1).TrimEnd());
    }

    [TestMethod]
    public void Paint_ControlCharactersAndBrokenSequences_PutsNoControlCharacterInACell()
    {
        const string Text = "a\e\nb\e[31\e]0;x\e\e[?25lc\u009b31md\u0085\a\0\u007fe\e";

        foreach (string option in new[] { "--wrap", "--no-multi-line", "--keep-right" })
        {
            ScreenFrame frame = Paint(Text, "--read0", option);

            for (int row = 0; row < Rows; row++)
            {
                Assert.IsFalse(frame.RowText(row).Any(char.IsControl), $"row {row} with {option}");
            }
        }
    }

    private static ScreenFrame Paint(string text, params string[] arguments)
    {
        (FzfAdvancedListSettings settings, Theme.FzfStyles styles) = AdvancedListMeasured.Of(arguments);
        ScreenFrame frame = new(new TerminalSize(Columns, Rows));
        FzfAdvancedListItem[] items = [new(new FzfListItem("first")), new(FzfListItem.FromAnsi(text))];
        new FzfAdvancedListPainter(settings, styles).Paint(frame, new FzfListArea(0, 0, Rows, Columns), new FzfAdvancedListView(items, 0));
        return frame;
    }
}
