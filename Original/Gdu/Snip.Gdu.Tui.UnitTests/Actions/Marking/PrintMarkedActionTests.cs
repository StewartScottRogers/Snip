using Snip.Gdu.Tui.Input;

namespace Snip.Gdu.Tui.Actions.Marking;

[TestClass]
public sealed class PrintMarkedActionTests
{
    [TestMethod]
    public void Run_MarkedItems_PrintsTheirPathsInTheListedOrderAfterQuittingAndUnmarksThem()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type("jj g p");
        int markedAfter = driver.Session.Browser.MarkedItems.Count;
        int selected = driver.Session.Browser.SelectedRow;

        driver.Type("Q");

        Assert.AreEqual(0, markedAfter);
        Assert.AreEqual(1, selected);
        Assert.AreSequenceEqual(["/work/t/big.bin", "/work/t/link", "/work/t"], driver.Session.Outcome!.PrintedLines);
    }

    [TestMethod]
    public void Run_Again_AddsToWhatIsPrintedAlsoWhenItWasBefore()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type(" pg pq");

        Assert.AreSequenceEqual(["/work/t/big.bin", "/work/t/big.bin"], driver.Session.Outcome!.PrintedLines);
    }

    [TestMethod]
    [DataRow("pq")]
    [DataRow(" q")]
    public void Run_NothingMarkedOrMarkedAndNotAskedFor_PrintsNothing(string keys) =>
        Assert.IsEmpty(SessionDriver.Showing(null, "/work/t").Type(keys).Session.Outcome!.PrintedLines);

    [TestMethod]
    public void Run_ThenCtrlC_PrintsOnlyWhereCtrlCQuitsAsQDoes()
    {
        SessionDriver ended = SessionDriver.Showing(null, "/work/t").Type(" p").Press(KeyKind.Interrupt);
        SessionDriver quit = SessionDriver.Showing(new GduTuiOptions { InterruptQuits = true }, "/work/t").Type(" p").Press(KeyKind.Interrupt);

        Assert.IsEmpty(ended.Session.Outcome!.PrintedLines);
        Assert.AreSequenceEqual(["/work/t/big.bin"], quit.Session.Outcome!.PrintedLines);
    }

    [TestMethod]
    public void Run_DeletionDisabled_StillPrints() =>
        Assert.AreSequenceEqual(
            ["/work/t/big.bin"],
            SessionDriver.Showing(new GduTuiOptions { DeletionIsDisabled = true }, "/work/t").Type(" pq").Session.Outcome!.PrintedLines);
}
