using System.Globalization;
using System.Text;
using Snip.Gdu.Tui.Devices;
using Snip.Gdu.Tui.Input;

namespace Snip.Gdu.Tui;

/// <summary>The mouse of <c>--mouse</c> in a screen of 90 by 10: the table is rows 2 to 8, counted from 0, and the footer row 9.</summary>
[TestClass]
public sealed class TuiMouseTests
{
    private const int Left = 0;
    private const int Middle = 1;
    private const int Right = 2;
    private const int WheelUp = 64;
    private const int WheelDown = 65;

    // Rows of /work/t, by size: big.bin, /a, the link, /empty.
    private const int BigRow = 2;
    private const int DirectoryRow = 3;
    private const int LinkRow = 4;
    private const int BlankRow = 8;
    private const int HeaderRow = 0;
    private const int FooterRow = 9;

    private readonly SessionDriver driver = Showing(new GduTuiOptions { UseMouse = true });

    [TestMethod]
    public void Click_OnARow_SelectsIt_HoweverFarRight()
    {
        Click(driver, 80, LinkRow);

        Assert.AreEqual(2, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void Click_BelowTheRows_SelectsTheFirst_AndOnABarNothing()
    {
        Click(driver, 5, LinkRow);
        Click(driver, 5, FooterRow);
        Click(driver, 5, HeaderRow);
        int kept = driver.Session.Browser.SelectedRow;
        Click(driver, 5, BlankRow);

        Assert.AreEqual(2, kept);
        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void Click_InAScrolledListing_SelectsTheRowShownThere()
    {
        driver.Rows(rows: 5);
        driver.Type("G");
        driver.Rows(rows: 5);

        Click(driver, 5, 2);

        Assert.AreEqual(2, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    [DataRow(5, DirectoryRow)]
    [DataRow(6, LinkRow)]
    public void Click_WhereThePressWasElsewhere_IsNone(int column, int row)
    {
        Send(driver, Left, 5, LinkRow);
        Send(driver, Left + 32, column, row);
        Send(driver, Left, column, row, isRelease: true);

        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    [DataRow(Right)]
    [DataRow(Middle)]
    [DataRow(32 + 3)]
    public void OtherButtonsAndMoves_SelectNothing(int code)
    {
        Send(driver, code, 5, LinkRow);
        Send(driver, code, 5, LinkRow, isRelease: true);

        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void Wheel_MovesTheSelectionByOne_WhereverItIs()
    {
        Send(driver, WheelDown, 0, HeaderRow);
        Send(driver, WheelDown, 5, BlankRow);
        Send(driver, WheelUp, 5, FooterRow);

        Assert.AreEqual(1, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void WheelToTheSide_DoesNothing()
    {
        Send(driver, 66, 5, LinkRow);
        Send(driver, 67, 5, LinkRow);

        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void DoubleClick_OnADirectory_OpensIt_AndOnTheParentRowGoesBack()
    {
        DoubleClick(driver, 5, DirectoryRow);
        string opened = driver.Session.Browser.CurrentPath;
        driver.Rows();
        DoubleClick(driver, 5, BigRow);

        Assert.AreEqual("/work/t/a", opened);
        Assert.AreEqual("/work/t", driver.Session.Browser.CurrentPath);
    }

    [TestMethod]
    public void DoubleClick_OnABar_OpensTheSelectedItemAsGdu()
    {
        Click(driver, 5, DirectoryRow);

        DoubleClick(driver, 5, FooterRow);

        Assert.AreEqual("/work/t/a", driver.Session.Browser.CurrentPath);
    }

    [TestMethod]
    [DataRow(500, "/work/t/a")]
    [DataRow(501, "/work/t")]
    public void TwoClicks_AreADoubleOne_WithinHalfASecond(int milliseconds, string listed)
    {
        Click(driver, 5, DirectoryRow);
        driver.Clock.Advance(TimeSpan.FromMilliseconds(milliseconds));
        ClickAtOnce(driver, 5, DirectoryRow);

        Assert.AreEqual(listed, driver.Session.Browser.CurrentPath);
    }

    [TestMethod]
    public void ARightClick_MakesTheLeftClickAfterItADoubleOne()
    {
        Send(driver, Right, 5, BigRow);
        Send(driver, Right, 5, BigRow, isRelease: true);
        driver.Session.Browser.Move(Movement.Down);

        ClickAtOnce(driver, 5, BigRow);

        Assert.AreEqual("/work/t/a", driver.Session.Browser.CurrentPath);
    }

    [TestMethod]
    public void DoubleClick_OnAFileWithViewingOff_SaysSo()
    {
        SessionDriver off = Showing(new GduTuiOptions { UseMouse = true, ViewingIsDisabled = true });

        DoubleClick(off, 5, BigRow);

        Assert.AreEqual(" Viewing files is disabled!", off.Rows()[0]);
    }

    [TestMethod]
    public void DoubleClick_InAnEmptyDirectory_DoesNothing()
    {
        SessionDriver empty = Showing(new GduTuiOptions { UseMouse = true }, "/work/t/empty");

        DoubleClick(empty, 5, BigRow);

        Assert.AreEqual("/work/t/empty", empty.Session.Browser.CurrentPath);
    }

    [TestMethod]
    public void DoubleClick_OnAFile_ViewsIt_AndTheViewerTakesNoMouse()
    {
        DoubleClick(driver, 5, BigRow);
        Send(driver, WheelDown, 5, LinkRow);

        Assert.IsTrue(driver.Session.IsCoveredByAPage);
        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
    }

    /// <summary>tcell's button 3 pressed is no button, and lets go of the one held.</summary>
    [TestMethod]
    public void AReportOfNoButton_LetsGoOfTheOneHeld()
    {
        Send(driver, Left, 5, LinkRow);
        Send(driver, 3, 5, LinkRow);

        Assert.AreEqual(2, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void Mouse_WithoutTheOption_DoesNothing()
    {
        SessionDriver off = Showing(new GduTuiOptions());

        Click(off, 5, LinkRow);
        Send(off, WheelDown, 5, LinkRow);

        Assert.AreEqual(0, off.Session.Browser.SelectedRow);
    }

    /// <summary>No click answers a question: neither one on its buttons, nor a double one, nor the wheel.</summary>
    [TestMethod]
    public void Mouse_OverTheQuestionBeforeADeletion_DoesNothing()
    {
        driver.Type("d");
        string[] asked = driver.Rows(rows: 20);

        for (int row = 0; row < 20; row++)
        {
            for (int column = 0; column < 90; column += 3)
            {
                DoubleClick(driver, column, row);
                Send(driver, WheelDown, column, row);
            }
        }

        CollectionAssert.AreEqual(asked, driver.Rows(rows: 20));
        Assert.IsTrue(driver.Session.IsCoveredByAPage);
        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void ClickOnABar_TakesTheMovesAndEnterFromTheTable_UntilAClickOnIt()
    {
        Click(driver, 5, HeaderRow);
        driver.Press(KeyKind.Down, KeyKind.Enter).Type("jG");
        int onABar = driver.Session.Browser.SelectedRow;
        Click(driver, 5, BigRow);
        driver.Type("j");

        Assert.AreEqual(0, onABar);
        Assert.AreEqual(1, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void ClickOnABar_LeavesTheOtherKeys_AndAPageGivesTheTableItsKeysBack()
    {
        Click(driver, 5, DirectoryRow);
        Click(driver, 5, FooterRow);

        driver.Type("l");
        string opened = driver.Session.Browser.CurrentPath;
        driver.Type("?").Press(KeyKind.Escape).Type("j");

        Assert.AreEqual("/work/t/a", opened);
        Assert.AreEqual(1, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void ClickOnTheTableWhileTypingAFilter_LeavesTheKeysToTheTable()
    {
        driver.Type("/").Rows();
        Click(driver, 40, DirectoryRow);

        driver.Type("qdj");

        Assert.IsNull(driver.Session.Outcome);
        Assert.IsFalse(driver.Session.IsCoveredByAPage);
        Assert.AreEqual(2, driver.Session.Browser.SelectedRow);
        Assert.AreEqual(string.Empty, driver.Session.Browser.Filters[Listing.ListingFilterKind.Name]);
    }

    [TestMethod]
    public void ClickOnTheFilterLine_TypesIntoItAgain()
    {
        driver.Type("/").Rows();
        Click(driver, 40, DirectoryRow);

        Click(driver, 2, FooterRow);
        driver.Type("big");

        Assert.AreEqual("big", driver.Session.Browser.Filters[Listing.ListingFilterKind.Name]);
    }

    [TestMethod]
    public void ClickOnABarWhileTypingAFilter_LeavesTheKeysToNothing_ButCtrlCStillEnds()
    {
        driver.Type("/").Rows();
        Click(driver, 60, FooterRow);

        driver.Type("jq").Press(KeyKind.Down);
        int selected = driver.Session.Browser.SelectedRow;
        driver.Press(KeyKind.Interrupt);

        Assert.AreEqual(0, selected);
        Assert.IsNotNull(driver.Session.Outcome);
    }

    [TestMethod]
    public void EnterInTheTableWhileTypingAFilter_OpensTheDirectory_AndTheKeysAreTheListingsAgain()
    {
        driver.Type("/").Rows();
        Click(driver, 40, DirectoryRow);

        driver.Press(KeyKind.Enter).Type("q");

        Assert.AreEqual("/work/t/a", driver.Session.Browser.CurrentPath);
        Assert.IsNotNull(driver.Session.Outcome);
    }

    [TestMethod]
    public void Mouse_OnTheDisks_SelectsMovesAndScans()
    {
        DiskSession disks = new(DiskSession.Scannable, new GduTuiOptions { UseMouse = true });
        SessionDriver shown = disks.Driver;
        shown.Rows();
        DiskBrowser browser = shown.Session.Disks!.Disks;

        Click(shown, 5, 4);
        int clicked = browser.SelectedRow;
        Send(shown, WheelUp, 5, 4);
        int wheeled = browser.SelectedRow;
        Send(shown, WheelDown, 5, 4);
        Click(shown, 5, 2);
        int onTheHeading = browser.SelectedRow;
        Click(shown, 5, BlankRow);
        DoubleClick(shown, 5, 3);
        shown.FinishWork();

        Assert.AreEqual(2, clicked);
        Assert.AreEqual(1, wheeled);
        Assert.AreEqual(1, onTheHeading);
        CollectionAssert.AreEqual(new[] { "/work/t" }, disks.Chosen);
    }

    private static SessionDriver Showing(GduTuiOptions options, string path = "/work/t")
    {
        SessionDriver shown = SessionDriver.Showing(options, path);
        shown.Rows();
        return shown;
    }

    // A click long enough after the one before not to make a double one of it.
    private static void Click(SessionDriver to, int column, int row)
    {
        to.Clock.Advance(TimeSpan.FromSeconds(1));
        ClickAtOnce(to, column, row);
    }

    private static void ClickAtOnce(SessionDriver to, int column, int row)
    {
        Send(to, Left, column, row);
        Send(to, Left, column, row, isRelease: true);
    }

    private static void DoubleClick(SessionDriver to, int column, int row)
    {
        Click(to, column, row);
        ClickAtOnce(to, column, row);
    }

    // As a terminal reports it, with cells counted from 1.
    private static void Send(SessionDriver to, int code, int column, int row, bool isRelease = false)
    {
        string report = string.Create(CultureInfo.InvariantCulture, $"\e[<{code};{column + 1};{row + 1}{(isRelease ? 'm' : 'M')}");
        foreach (KeyPress key in new KeyDecoder().Decode(Encoding.ASCII.GetBytes(report)))
        {
            to.Session.Press(key);
        }
    }
}
