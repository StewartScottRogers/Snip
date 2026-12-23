namespace Snip.Gdu.Tui;

[TestClass]
public sealed class QuitQuestionTextTests
{
    [TestMethod]
    public void AfterScan_WithTheExportKey_NamesIt() =>
        Assert.AreEqual(
            "Do you really want to quit gdu?\n\nThis scan took 5s and the results are not saved.\nChoose \"no\" and press Shift+E to export them first.",
            QuitQuestionText.AfterScan(TimeSpan.FromSeconds(5), canExport: true));

    [TestMethod]
    public void AfterScan_WithoutIt_DoesNot() =>
        Assert.EndsWith("the results are not saved.", QuitQuestionText.AfterScan(TimeSpan.FromSeconds(5), canExport: false));

    [TestMethod]
    public void DuringScan_AsksWhetherToAbandonIt() =>
        Assert.AreEqual(
            "A scan has been running for 4s.\n\nDo you really want to quit gdu and abandon it?",
            QuitQuestionText.DuringScan(TimeSpan.FromSeconds(4)));
}
