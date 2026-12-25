using Snip.Gdu.Report.Json;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Listing;

[TestClass]
public sealed class ListingViewTests
{
    [TestMethod]
    public void Draw_OldBarsAndColumns_AlignTheParentRow()
    {
        GduTuiOptions options = new() { UseUnicodeBars = false, ShowItemCount = true, ShowModificationTime = true, TimeZone = TimeZoneInfo.CreateCustomTimeZone("x", TimeSpan.FromHours(2), "x", "x") };

        string[] rows = SessionDriver.Showing(options, "/work/t").Type("jl").Rows();

        Assert.AreEqual(new string(' ', 52) + "/..", rows[2]);
        Assert.AreEqual("    4.9 KiB [########  ]      1 2026-05-05 12:20:30 /b", rows[3]);
    }

    [TestMethod]
    public void Draw_ApparentSize_IsTheSizeAndTheBar()
    {
        string export = """[1,2,{"progname":"gdu"},[{"name":"/l"},{"name":"f","asize":300,"dsize":4096},{"name":"g","asize":100,"dsize":8192}]]""";
        SessionDriver driver = new(new GduTuiOptions { ShowApparentSize = true });
        driver.Session.List(new TreeLoadResult(JsonAnalysisReader.Read(export, false).Root, null));

        string[] rows = driver.Rows();

        Assert.AreEqual("      300 B ███████▌  ▏f", rows[2]);
        Assert.AreEqual("      100 B ██▌       ▏g", rows[3]);
    }

    [TestMethod]
    public void Draw_BlockSize_IsAllNumber()
    {
        GduTuiOptions options = new() { SizeText = new TextListingOptions { BlockSize = 1024, BlockSuffix = "k" } };

        string[] rows = SessionDriver.Showing(options, "/work/t").Rows();

        Assert.AreEqual("        69k █████████▏▏big.bin", rows[2]);
        Assert.AreEqual(" Total disk usage: 75k Apparent size: 75k Items: 7 Sorting by: size desc", rows[^1]);
    }

    [TestMethod]
    public void Draw_SymlinkTarget_FollowsTheName()
    {
        SessionDriver driver = SessionDriver.Showing(new GduTuiOptions { ShowSymlinkTarget = true }, "/work/t");
        ScreenBuffer screen = driver.Session.Draw(80, 10);

        Assert.AreEqual("@       9 B           ▏link -> a/one.txt", SessionDriver.Rows(screen)[4]);
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(14), IsBold: true), screen[4, 23].Style);
        Assert.AreEqual(new CellStyle(default, IsBold: true), screen[4, 31].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(11), IsBold: true), driver.Type("jjIk").Type("kk").Session.Draw(80, 10)[4, 23].Style);
    }

    [TestMethod]
    public void Draw_NarrowTerminal_WrapsTheBarsAndCutsTheRows()
    {
        string[] rows = SessionDriver.Showing(null, "/work/t").Rows(27, 6);

        Assert.AreSequenceEqual(
            [
                " gdu ~ Use arrow keys to",
                " --- /work/t ---",
                "   68.4 KiB █████████▏▏big.",
                "    5.9 KiB ▋         ▏/a",
                "@       9 B           ▏link",
                " Total disk usage: 74.2",
            ],
            rows);
    }

    [TestMethod]
    public void Draw_SeveralRoots_ShowsTheirPaths()
    {
        string[] rows = SessionDriver.Showing(null, "/work/t", "/work/u").Rows();

        Assert.AreEqual(" --- (multiple) ---", rows[1]);
        Assert.AreEqual("        1 B           ▏/work/u", rows[3]);
    }

    [TestMethod]
    public void Draw_Colours_AreGdus()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type("I");

        ScreenBuffer screen = driver.Session.Draw(90, 10);

        CellStyle ignored = new(TerminalColour.Palette(11), IsBold: true);
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(11)), screen[2, 0].Style);
        Assert.AreEqual(ignored, screen[2, 10].Style);
        Assert.AreEqual(ignored, screen[2, 24].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(15), TerminalColour.Palette(2), IsBold: true), screen[3, 0].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.Rgb(0xE67100), IsBold: true), screen[4, 8].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.Rgb(0x3498DB), IsBold: true), screen[5, 24].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.Rgb(0xFFFFFF), TerminalColour.Rgb(0x2479D0), IsBold: true), screen[9, 19].Style);
    }

    [TestMethod]
    public void Draw_WithoutColours_IsBlackAndWhite()
    {
        ScreenBuffer screen = SessionDriver.Showing(new GduTuiOptions { UseColours = false }, "/work/t").Session.Draw(90, 10);

        Assert.AreEqual(new CellStyle(TerminalColour.Palette(15), TerminalColour.Palette(8), IsBold: true), screen[2, 0].Style);
        Assert.AreEqual(new CellStyle(default, IsBold: true), screen[3, 24].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(0), TerminalColour.Palette(15)), screen[9, 1].Style);
        Assert.AreEqual(new CellStyle(default, TerminalColour.Rgb(0x2479D0)), screen[9, 89].Style);
    }

    [TestMethod]
    public void Draw_AnIgnoredDirectoryAmongRoots_KeepsItsPath() =>
        Assert.AreEqual("    5.9 KiB           ▏/a", SessionDriver.Showing(null, "/work/t").Type("jI").Rows()[3]);

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Draw_MarkedItems_AreCountedInTheBarsOwnColours(bool useColours)
    {
        SessionDriver driver = SessionDriver.Showing(new GduTuiOptions { UseColours = useColours }, "/work/t").Type("  ");

        ScreenBuffer screen = driver.Session.Draw(110, 10);

        Assert.StartsWith(" Selected items: 2 Total disk usage: 74.2 KiB Apparent size:", SessionDriver.Rows(screen)[9]);
        TerminalColour bar = TerminalColour.Rgb(0x2479D0);
        TerminalColour white = TerminalColour.Palette(15);
        TerminalColour black = TerminalColour.Palette(0);
        CellStyle own = new(TerminalColour.Rgb(0), bar);
        CellStyle text = useColours ? own : new(black, white);
        Assert.AreEqual(own, screen[9, 1].Style);
        Assert.AreEqual(useColours ? new CellStyle(TerminalColour.Rgb(0xFFFFFF), bar, IsBold: true) : text with { IsBold = true }, screen[9, 17].Style);
        Assert.AreEqual(text, screen[9, 19].Style);
    }

    /// <summary>The blue of a marked row goes on to one column past the longest row; an ignored one has none.</summary>
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Draw_MarkedRow_IsBlueToOneColumnPastTheLongestRow(bool useColours)
    {
        SessionDriver driver = SessionDriver.Showing(new GduTuiOptions { UseColours = useColours }, "/work/t").Type("    kkI");

        ScreenBuffer screen = driver.Session.Draw(110, 10);

        // Rows 2 to 5: marked, marked and ignored, marked and selected, marked.
        int width = SessionDriver.Rows(screen)[2..6].Max(row => row.Length);
        TerminalColour blue = TerminalColour.Palette(12);
        TerminalColour selected = useColours ? TerminalColour.Palette(2) : TerminalColour.Palette(8);
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(15), blue), screen[2, 0].Style);
        Assert.AreSequenceEqual([blue, default, selected, blue], Enumerable.Range(2, 4).Select(row => screen[row, width].Style.Background));
        Assert.AreSequenceEqual([default, default, default, default], Enumerable.Range(2, 4).Select(row => screen[row, width + 1].Style));
    }

    // As gdu 6.0.0 drew it in a pseudo-terminal of that many columns, each row as long as the screen is wide.
    [TestMethod]
    [DataRow(60, true)]
    [DataRow(120, true)]
    [DataRow(140, false)]
    public void Draw_NameTooLongForTheRow_IsMarkedOnlyOnceItIsLongerThanTheBytesPrinted(int columns, bool isMarked)
    {
        string name = "k" + string.Concat(Enumerable.Repeat("abcdefghij", 15));
        string export = $$"""[1,2,{"progname":"gdu"},[{"name":"/l"},{"name":"{{name}}","asize":200,"dsize":200}]]""";
        SessionDriver driver = new();
        driver.Session.List(new TreeLoadResult(JsonAnalysisReader.Read(export, false).Root, null));

        string row = driver.Rows(columns, 7)[2];

        Assert.AreEqual(columns, row.Length);
        Assert.AreEqual(isMarked, row.EndsWith('…'));
    }

    [TestMethod]
    public void Draw_TimeFilter_IsNamedInTheFooter() =>
        Assert.EndsWith(
            " Sorting by: size desc Filtered by: x",
            SessionDriver.Showing(new GduTuiOptions { TimeFilterText = " Filtered by: x" }, "/work/t").Rows(120)[^1]);
}
