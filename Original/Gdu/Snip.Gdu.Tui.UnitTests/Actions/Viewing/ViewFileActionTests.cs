using Snip.Gdu.Tui.Input;

namespace Snip.Gdu.Tui.Actions.Viewing;

[TestClass]
public sealed class ViewFileActionTests
{
    [TestMethod]
    public void Run_Disabled_SaysSo()
    {
        SessionDriver driver = SessionDriver.Showing(new GduTuiOptions { ViewingIsDisabled = true }, "/work/t");

        Assert.AreEqual(" Viewing files is disabled!", driver.Type("v").Rows()[0]);
    }

    [TestMethod]
    public void Run_ADirectoryOrNothing_DoesNothing()
    {
        FakeViewedFiles files = new();
        SessionDriver driver = SessionDriver.Showing(null, "/work/t");
        driver.Press(KeyKind.Down);
        string before = driver.All();

        new ViewFileAction(files).Run(driver.Session);
        Assert.AreEqual(before, driver.FinishWork().All());

        SessionDriver empty = new();
        new ViewFileAction(files).Run(empty.Session);
        Assert.DoesNotContain("Error", empty.FinishWork().All());
    }

    [TestMethod]
    public void Catalogue_V_Views() => Assert.IsInstanceOfType<ViewFileAction>(KeyActionCatalogue.Find('v'));
}
