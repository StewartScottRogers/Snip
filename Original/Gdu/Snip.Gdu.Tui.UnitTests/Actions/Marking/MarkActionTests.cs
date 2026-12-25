using Snip.Gdu.Tui.Input;

namespace Snip.Gdu.Tui.Actions.Marking;

[TestClass]
public sealed class MarkActionTests
{
    [TestMethod]
    public void Run_AnItem_MarksItCountsItAndSelectsTheNextRow()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type(" j ");

        Assert.AreSequenceEqual(
            [
                " --- /work/t ---",
                "   68.4 KiB █████████▏▏✓ big.bin",
                "    5.9 KiB ▋         ▏  /a",
                "@       9 B           ▏✓ link",
                "e       0 B           ▏  /empty",
            ],
            driver.Rows()[1..6]);
        Assert.StartsWith(" Selected items: 2 Total disk usage: 74.2 KiB", driver.Rows()[^1]);
        Assert.AreEqual("empty", driver.Session.Browser.SelectedItem!.Name);
    }

    [TestMethod]
    public void Run_TheLastRowTwice_MarksAndUnmarksIt()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type("G ");
        string marked = driver.Rows()[5];

        driver.Type(" ");

        Assert.AreEqual("e       0 B           ▏✓ /empty", marked);
        Assert.AreEqual("e       0 B           ▏/empty", driver.Rows()[5]);
        Assert.StartsWith(" Total disk usage:", driver.Rows()[^1]);
    }

    [TestMethod]
    public void Run_NoItemSelected_MarksNothing()
    {
        SessionDriver onParentRow = SessionDriver.Showing(null, "/work/t").Type("jl ");
        SessionDriver beforeATree = new SessionDriver().Type(" ");

        Assert.IsEmpty(onParentRow.Session.Browser.MarkedItems);
        Assert.AreEqual(0, onParentRow.Session.Browser.SelectedRow);
        Assert.IsEmpty(beforeATree.Session.Browser.MarkedItems);
    }

    [TestMethod]
    [DataRow("acmBI", 1)]
    [DataRow("s", 0)]
    [DataRow("n", 0)]
    [DataRow("C", 0)]
    [DataRow("M", 0)]
    public void Run_ThenOtherKeys_StaysMarkedUntilTheListingIsSorted(string keys, int expected)
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type(" ").Type(keys);

        Assert.HasCount(expected, driver.Session.Browser.MarkedItems);
    }

    [TestMethod]
    public void Run_ThenEnterAndLeaveADirectory_UnmarksBothTimes()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type(" l");
        int entered = driver.Session.Browser.MarkedItems.Count;
        driver.Type("j ");
        string[] inside = driver.Rows()[2..4];

        driver.Type("h");

        Assert.AreEqual(0, entered);
        Assert.AreSequenceEqual([new string(' ', 25) + "/..", "    4.9 KiB ████████▎ ▏✓ /b"], inside);
        Assert.IsEmpty(driver.Session.Browser.MarkedItems);
    }

    [TestMethod]
    public void Run_NearTheEndOfALongListing_ScrollsAsLittleAsShowsTheNextRow()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type("G");
        driver.Rows(rows: 5);

        driver.Type("kk ");

        Assert.Contains("✓ /a", driver.Rows(rows: 5)[2]);
        Assert.Contains("link", driver.Rows(rows: 5)[3]);
    }
}
