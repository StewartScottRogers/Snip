using Snip.Gdu.Report.Json;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Listing;

/// <summary>
/// The frames the pinned gdu 6.0.0 drew in a pseudo-terminal for the same export and a config file with every key of
/// <c>style:</c> and <c>sorting:</c>.
/// </summary>
[TestClass]
public sealed class ConfiguredListingViewTests
{
    private const string Export = """
        [1,2,{"progname":"gdu"},
        [{"name":"/exported"},
        {"name":"big.bin","asize":70000,"dsize":70000},
        [{"name":"a"},{"name":"one.txt","asize":5000,"dsize":5000},{"name":"two.txt","asize":3000,"dsize":3000}],
        {"name":"mid.txt","asize":20000,"dsize":20000}]]
        """;

    private const string FooterStart = " Total disk usage: 95.7 KiB Apparent size: 95.7 KiB Items: 5 Sorting by: ";

    private static readonly GduTuiOptions EveryKey = new()
    {
        Colours = new GduTuiColours
        {
            FooterText = "white",
            FooterBackground = "#112233",
            FooterNumber = "yellow",
            SelectedRowText = "black",
            SelectedRowBackground = "aqua",
            MarkedRowText = "black",
            MarkedRowBackground = "orange",
            RowNumber = "lime",
            DirectoryName = "#ff00ff",
            HeaderText = "white",
            HeaderBackground = "#332211",
        },
        UseUnicodeBars = false,
        ShowBarPercentage = true,
        ShowItemCountBar = true,
        ShowItemCount = true,
        SortBy = "name",
        SortOrder = "asc",
    };

    private static readonly TerminalColour White = TerminalColour.Palette(15);
    private static readonly TerminalColour FooterBackground = TerminalColour.Rgb(0x112233);

    [TestMethod]
    public void Draw_EveryKey_IsGdusFrame()
    {
        ScreenBuffer screen = Showing(EveryKey).Session.Draw(130, 6);

        Assert.AreSequenceEqual(
            [
                " gdu ~ Use arrow keys to navigate, press ? for help",
                " --- /exported ---",
                "    7.8 KiB   8.2% [          ]      2  [#####     ] /a",
                "   68.4 KiB  71.4% [#######   ]      1  [##        ] big.bin",
                "   19.5 KiB  20.4% [##        ]      1  [##        ] mid.txt",
                FooterStart + "name asc",
            ],
            SessionDriver.Rows(screen));
        CellStyle number = new(TerminalColour.Palette(10), IsBold: true);
        Assert.AreEqual(new CellStyle(White, TerminalColour.Rgb(0x332211)), screen[0, 1].Style);
        Assert.AreEqual(TerminalColour.Rgb(0x332211), screen[0, 129].Style.Background);
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(0), TerminalColour.Palette(14), IsBold: true), screen[2, 4].Style);
        Assert.AreEqual((number, number), (screen[3, 3].Style, screen[3, 37].Style));
        Assert.AreEqual(new CellStyle(default, IsBold: true), screen[3, 14].Style);
        Assert.AreEqual(new CellStyle(White, FooterBackground), screen[5, 1].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(11), FooterBackground, IsBold: true), screen[5, 19].Style);
        Assert.AreEqual(FooterBackground, screen[5, 129].Style.Background);
    }

    [TestMethod]
    public void Draw_EveryKeyWithAMark_IsGdusRows()
    {
        SessionDriver driver = Showing(EveryKey).Type(" jj");

        ScreenBuffer screen = driver.Session.Draw(130, 6);

        string[] rows = SessionDriver.Rows(screen);
        Assert.AreEqual("    7.8 KiB   8.2% [          ]      2  [#####     ] ✓ /a", rows[2]);
        Assert.AreEqual("   68.4 KiB  71.4% [#######   ]      1  [##        ]   big.bin", rows[3]);
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(0), TerminalColour.Rgb(0xFFA500), IsBold: true), screen[2, 4].Style);
    }

    [TestMethod]
    public void Draw_DirectoriesInTheirColour_WhenNotSelected() =>
        Assert.AreEqual(new CellStyle(TerminalColour.Rgb(0xFF00FF), IsBold: true), Showing(EveryKey).Type("j").Session.Draw(130, 6)[2, 53].Style);

    [TestMethod]
    public void Draw_HiddenHeader_GivesItsRowToTheListing()
    {
        SessionDriver driver = Showing(EveryKey with { HeaderIsHidden = true });

        string[] rows = driver.Rows(130, 5);
        string[] opened = driver.Press(KeyKind.Enter).Rows(130, 5);

        Assert.AreEqual(" --- /exported ---", rows[0]);
        Assert.EndsWith("/a", rows[1]);
        Assert.EndsWith("mid.txt", rows[3]);
        Assert.AreEqual(FooterStart + "name asc", rows[4]);
        Assert.AreEqual(new string(' ', 53) + "/..", opened[1]);
        Assert.AreEqual("    4.9 KiB  62.5% [######    ]      1  [#####     ] one.txt", opened[2]);
    }

    [TestMethod]
    public void Draw_NoColours_HasTheFootersOwnFillAfterItsText()
    {
        ScreenBuffer screen = Showing(EveryKey with { UseColours = false }).Session.Draw(130, 6);

        Assert.AreEqual(new CellStyle(TerminalColour.Palette(0), White), screen[5, 1].Style);
        Assert.AreEqual(FooterBackground, screen[5, 129].Style.Background);
        Assert.AreEqual(new CellStyle(White, TerminalColour.Rgb(0x332211)), screen[0, 1].Style);
        Assert.AreEqual(new CellStyle(default, IsBold: true), screen[3, 3].Style);
    }

    [TestMethod]
    public void Draw_BeforeThereIsATree_HasTheFootersColours()
    {
        ScreenBuffer screen = new SessionDriver(EveryKey).Session.Draw(60, 6);

        Assert.StartsWith(" No items to display.", SessionDriver.Rows(screen)[5]);
        Assert.AreEqual(new CellStyle(White, FooterBackground), screen[5, 1].Style);
    }

    [TestMethod]
    [DataRow("nosuch", "nosuch desc")]
    [DataRow("\e[31mX[red]Z", "[31mXZ desc")]
    public void Draw_SortNameGduDoesNotKnow_IsNamedInTheFooterUntilAKeySorts(string name, string shown)
    {
        SessionDriver driver = Showing(new GduTuiOptions { SortBy = name });

        Assert.AreEqual(FooterStart + shown, driver.Rows(130, 6)[5]);
        Assert.AreEqual(FooterStart + "size asc", driver.Type("s").Rows(130, 6)[5]);
    }

    private static SessionDriver Showing(GduTuiOptions options)
    {
        SessionDriver driver = new(options);
        driver.Session.List(new TreeLoadResult(JsonAnalysisReader.Read(Export, false).Root, null));
        return driver;
    }
}
