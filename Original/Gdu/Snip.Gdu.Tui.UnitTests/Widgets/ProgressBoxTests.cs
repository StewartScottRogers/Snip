using Snip.Gdu.Report.Text;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

[TestClass]
public sealed class ProgressBoxTests
{
    [TestMethod]
    public void Draw_IsGdusProgressModal()
    {
        ScanTreeLoad scan = FixtureTree.Load("/work/t");
        scan.Run();

        string[] rows = Draw(NewBox(scan), 60, 14);

        Assert.AreSequenceEqual(
            [
                " ┌───────────────────── Scanning... ─────────────────────┐",
                " │                                                       │",
                " │                                                       │",
                " │  Total items: 7, size: 74.2 KiB, elapsed time: 4s     │",
                " │                                                       │",
                " │                                                       │",
                " │                                                       │",
                " └───────────────────────────────────────────────────────┘",
            ],
            rows[3..11]);
    }

    [TestMethod]
    public void Draw_SeveralRoots_NumbersTheOneScanned()
    {
        ScanTreeLoad scan = new(_ => throw new InvalidOperationException(), IncludeEverythingScanFilter.Instance, ["/a", "/b"]);
        ProgressBox box = NewBox(scan);

        string scanning = Draw(box, 60, 14)[3];
        box.Press(new KeyPress(KeyKind.Escape));

        Assert.Contains(" Scanning 1/2... ", scanning);
        Assert.Contains(" Stopping scan... ", Draw(box, 60, 14)[3]);
    }

    private static ProgressBox NewBox(ScanTreeLoad scan) =>
        new(new TuiTheme(useColours: true), scan, new TextListingOptions(), () => TimeSpan.FromSeconds(3.6), () => { });

    private static string[] Draw(ProgressBox box, int columns, int rows)
    {
        ScreenBuffer screen = new(columns, rows);
        box.Draw(screen);
        return SessionDriver.Rows(screen);
    }

    [TestMethod]
    [DataRow('q', false)]
    [DataRow('Q', false)]
    [DataRow('s', true)]
    public void Press_LeavesTheQuittingKeysToTheUi(char key, bool isTaken) =>
        Assert.AreEqual(isTaken, NewBox(FixtureTree.Load("/work/t")).Press(KeyPress.Typed(key)));

    [TestMethod]
    public void Press_CtrlC_IsLeftToTheUi() =>
        Assert.IsFalse(NewBox(FixtureTree.Load("/work/t")).Press(new KeyPress(KeyKind.Interrupt)));

    [TestMethod]
    public void Stop_IsTrueOnlyTheFirstTime()
    {
        ProgressBox box = NewBox(FixtureTree.Load("/work/t"));

        Assert.IsTrue(box.Stop());
        Assert.IsFalse(box.Stop());
    }
}
