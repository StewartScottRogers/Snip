using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Actions.Export;

[TestClass]
public sealed class ExportActionTests
{
    private static readonly string[] Dialog =
    [
        "               ╔══════════════ Export data to JSON ═════════════╗",
        "               ║                                                ║",
        "               ║ File name export.json                          ║",
        "               ║                                                ║",
        "               ║                     Export                     ║",
        "               ║                                                ║",
        "               ╚════════════════════════════════════════════════╝",
    ];

    private readonly FakeExportFiles files = new();

    [TestMethod]
    public void Catalogue_HasTheExportKey() => Assert.IsInstanceOfType<ExportAction>(KeyActionCatalogue.Find('E'));

    [TestMethod]
    public void Run_Listing_ShowsGdusDialogAsMeasured()
    {
        SessionDriver driver = Open();

        ScreenBuffer screen = driver.Session.Draw(80, 24);

        string[] rows = SessionDriver.Rows(screen);
        for (int row = 0; row < Dialog.Length; row++)
        {
            Assert.AreEqual(Dialog[row][15..], rows[8 + row][15..65]);
        }

        Assert.AreEqual(TerminalColour.Palette(11), screen[10, 17].Style.Foreground);
        Assert.AreEqual(TerminalColour.Palette(12), screen[10, 27].Style.Background);
        Assert.AreEqual(TerminalColour.Palette(12), screen[10, 56].Style.Background);
        Assert.AreEqual(TerminalColour.Palette(12), screen[12, 37].Style.Background);
        Assert.AreEqual((10, 38), screen.Cursor);
    }

    [TestMethod]
    public void Run_WithoutColours_DrawsTheFieldInGrey()
    {
        SessionDriver driver = SessionDriver.Showing(new GduTuiOptions { UseColours = false }, "/work/t");
        new ExportAction(files).Run(driver.Session);

        ScreenBuffer screen = driver.Session.Draw(80, 24);

        Assert.AreEqual(TerminalColour.Rgb(0x969696), screen[10, 27].Style.Background);
    }

    [TestMethod]
    [DataRow(nameof(KeyKind.Tab))]
    [DataRow(nameof(KeyKind.BackTab))]
    [DataRow(nameof(KeyKind.Enter))]
    public void Press_FromTheField_MovesToTheButton(string key)
    {
        SessionDriver driver = Open().Press(Enum.Parse<KeyKind>(key)).Type("qx ");

        ScreenBuffer screen = driver.Session.Draw(80, 24);

        Assert.AreEqual(TerminalColour.Palette(15), screen[12, 37].Style.Background);
        Assert.AreEqual(TerminalColour.Palette(12), screen[12, 37].Style.Foreground);
        Assert.IsNull(screen.Cursor);
        Assert.IsNull(driver.Session.Outcome);
        Assert.Contains("File name export.json ", SessionDriver.Rows(screen)[10]);
        Assert.IsEmpty(files.Written);
    }

    [TestMethod]
    public void Press_TabTwice_ComesBackToTheField()
    {
        SessionDriver driver = Open().Press(KeyKind.Tab, KeyKind.Tab).Type("x");

        Assert.Contains("File name export.jsonx", driver.All());
    }

    [TestMethod]
    public void Press_EnterTwice_WritesTheWholeTreeToTheNameShown()
    {
        SessionDriver driver = Open("jl");

        driver.Press(KeyKind.Enter, KeyKind.Enter);
        string progress = driver.All(80, 24);
        driver.FinishWork();

        (string Path, string Export) written = files.Written.Single();
        Assert.AreEqual("export.json", written.Path);
        Assert.Contains("\"progname\":\"gdu\",\"progver\":\"v6.0.0\"", written.Export);
        Assert.Contains("[{\"name\":\"/work/t\"", written.Export);
        Assert.Contains("{\"name\":\"big.bin\",\"asize\":70000,\"dsize\":70000", written.Export);
        Assert.Contains("╔══════════════ Export data to JSON ═════════════╗", progress);
        Assert.Contains("║             Export in progress...              ║", progress);
        Assert.DoesNotContain("Export", driver.All(80, 24));
    }

    [TestMethod]
    public void Press_TypedName_WritesThere()
    {
        SessionDriver driver = Open().Press(KeyKind.DeleteLine).Type("other.json");

        driver.Press(KeyKind.Enter, KeyKind.Enter).FinishWork();

        Assert.AreEqual("other.json", files.Written.Single().Path);
    }

    [TestMethod]
    public void Press_Escape_ClosesTheDialogAndTheNextOneStartsAgainAtExportJson()
    {
        SessionDriver driver = Open().Press(KeyKind.DeleteLine).Type("abandoned").Press(KeyKind.Escape);
        string closed = driver.All(80, 24);

        new ExportAction(files).Run(driver.Session);
        driver.Press(KeyKind.Enter, KeyKind.Enter).FinishWork();

        Assert.DoesNotContain("Export data", closed);
        Assert.AreEqual("export.json", files.Written.Single().Path);
    }

    [TestMethod]
    public void Press_InterruptInTheDialog_EndsTheUi() => Assert.IsNotNull(Open().Press(KeyKind.Interrupt).Session.Outcome);

    [TestMethod]
    [DataRow("q", true)]
    [DataRow("Q", true)]
    [DataRow("E", false)]
    public void Press_WhileWriting_OnlyQuittingDoesAnything(string key, bool quits)
    {
        SessionDriver driver = Open().Press(KeyKind.Enter, KeyKind.Enter);

        driver.Type(key);

        Assert.AreEqual(quits, driver.Session.Outcome is not null);
        Assert.DoesNotContain("File name", driver.All(80, 24));
    }

    [TestMethod]
    public void Press_PathThatCannotBeWritten_ShowsTheError()
    {
        files.Error = "Error creating file: open x: is a directory";
        SessionDriver driver = Open();

        driver.Press(KeyKind.Enter, KeyKind.Enter).FinishWork();
        string shown = driver.All(80, 24);

        Assert.Contains("Error creating file: open", shown);
        Assert.Contains("x: is a directory", shown);
        Assert.DoesNotContain("Export in progress", shown);
        Assert.DoesNotContain("Error creating", driver.Press(KeyKind.Enter).All(80, 24));
    }

    [TestMethod]
    public void Press_SeveralRoots_SaysExportIsNotSupported()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t", "/work/u");
        new ExportAction(files).Run(driver.Session);

        driver.Press(KeyKind.Enter, KeyKind.Enter).FinishWork();

        Assert.AreEqual("Export is not supported when multiple directories are scanned", driver.Rows()[0].Trim());
        Assert.IsEmpty(files.Written);
    }

    [TestMethod]
    public void Run_WithoutATree_DoesNothing()
    {
        SessionDriver driver = new();

        new ExportAction(files).Run(driver.Session);

        Assert.DoesNotContain("Export data", driver.All(80, 24));
    }

    [TestMethod]
    public void Draw_OnASmallScreen_DoesNotFail()
    {
        SessionDriver driver = Open();

        Assert.HasCount(4, driver.Rows(12, 4));
        Assert.HasCount(2, driver.Press(KeyKind.Enter, KeyKind.Enter).Rows(12, 2));
    }

    [TestMethod]
    public void Press_QAfterALongScan_AsksAndNamesShiftE()
    {
        SessionDriver driver = new();
        driver.Session.Scan(FixtureTree.Load("/work/t"), driver.Session.List);
        driver.Clock.Advance(TimeSpan.FromSeconds(5));
        driver.FinishWork();

        string question = driver.Type("q").All(80, 24);

        Assert.Contains("Choose \"no\" and press Shift+E to", question);
    }

    private SessionDriver Open(string keysBefore = "")
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type(keysBefore);
        new ExportAction(files).Run(driver.Session);
        return driver;
    }
}
