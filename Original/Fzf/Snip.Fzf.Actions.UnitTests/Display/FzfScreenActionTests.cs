namespace Snip.Fzf.Actions.Display;

/// <summary><c>bell</c>, <c>clear-screen</c>, <c>toggle-zoom</c> and <c>print</c>, measured with fzf 0.76.0 under <c>script</c> in WSL on 2026-12-21.</summary>
[TestClass]
public sealed class FzfScreenActionTests
{
    [TestMethod]
    public async Task Bell_RingsOncePerAction()
    {
        DisplayHarness harness = new();

        await harness.RunAsync("bell");
        await harness.RunAsync("bell");

        Assert.AreEqual(2, harness.Display.Bells);
    }

    [TestMethod]
    public async Task ClearScreen_ClearsAndRedrawsOnce()
    {
        DisplayHarness harness = new();

        await harness.RunAsync("clear-screen");

        Assert.AreEqual(1, harness.Display.Redraws);
    }

    [TestMethod]
    public async Task ToggleZoom_WithHeight_ZoomsTheFinderAndBack()
    {
        DisplayHarness harness = new();

        await harness.RunAsync("toggle-zoom");
        bool once = harness.Display.IsZoomed;
        await harness.RunAsync("toggle-zoom");

        Assert.IsTrue(once);
        Assert.IsFalse(harness.Display.IsZoomed);
        Assert.AreEqual(0, harness.Display.PaneZooms);
    }

    [TestMethod]
    public async Task ToggleZoom_FullScreen_ZoomsTheFloatingPaneOnly()
    {
        DisplayHarness harness = new();
        harness.Display.IsFullScreen = true;

        await harness.RunAsync("toggle-zoom");

        Assert.IsFalse(harness.Display.IsZoomed);
        Assert.AreEqual(1, harness.Display.PaneZooms);
    }

    [TestMethod]
    public async Task Print_QueuesEachLineInOrder_AnEmptyOneIncluded()
    {
        DisplayHarness harness = new();

        await harness.RunAsync("print", "p1");
        await harness.RunAsync("print", string.Empty);
        await harness.RunAsync("print", "p2");

        CollectionAssert.AreEqual(new[] { "p1", string.Empty, "p2" }, harness.Display.Printed);
    }
}
