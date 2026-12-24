using Snip.Gdu.Analysis;
using Snip.Gdu.Report.Json;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Actions.Marking;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Listing;

/// <summary>The column and the colours of marked rows, as gdu 6.0.0 drew them in a pseudo-terminal.</summary>
[TestClass]
public sealed class ListingRowFormatterTests
{
    private static readonly CellStyle Marked = new(TerminalColour.Palette(15), TerminalColour.Palette(12));

    private readonly DirectoryBrowser browser = new(new DiskItemOrder('/'), new ListingColumns(false, false, ShowItemCount: true, ShowModificationTime: true));

    [TestMethod]
    public void Format_SomethingMarked_PutsAColumnBeforeEveryName()
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        string before = TextOf(Format(0));

        browser.ToggleMark(browser.SelectedItem!);

        Assert.AreEqual("   68.4 KiB █████████▏▏     1 2026-05-05 10:20:30 big.bin", before);
        Assert.AreEqual("   68.4 KiB █████████▏▏     1 2026-05-05 10:20:30 ✓ big.bin", TextOf(Format(0)));
        Assert.AreEqual("    5.9 KiB ▋         ▏     3 2026-05-05 10:20:30   /a", TextOf(Format(1)));
    }

    [TestMethod]
    public void Format_ParentRowWhileSomethingIsMarked_IsAlignedWithTheNames()
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        browser.Move(Input.Movement.Down);
        browser.OpenSelected();
        browser.Move(Input.Movement.Down);

        browser.ToggleMark(browser.SelectedItem!);

        Assert.AreEqual(TextOf(Format(1)).IndexOf("/b", StringComparison.Ordinal), TextOf(Format(0)).IndexOf("/..", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Format_MarkedRow_IsWhiteOnBlueAndBoldAfterTheFlag(bool useColours)
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        browser.Move(Input.Movement.Down);
        browser.ToggleMark(browser.SelectedItem!);

        CellStyle[] styles = [.. Format(1, useColours).Cells.Select(cell => cell.Style)];

        Assert.AreEqual(Marked, styles[0]);
        Assert.IsTrue(styles[1..].All(style => style == Marked with { IsBold = true }));
    }

    [TestMethod]
    public void Format_MarkedLinkWithItsTarget_HasNoColourOfItsOwn()
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        browser.MarkedItems.Add(browser.Rows[2].Item!);

        StyledText row = Format(2, useColours: true, showSymlinkTarget: true);

        Assert.EndsWith("✓ link -> a/one.txt", TextOf(row));
        Assert.IsTrue(row.Cells.Skip(1).All(cell => cell.Style == Marked with { IsBold = true }));
    }

    [TestMethod]
    public void Format_MarkedAndIgnored_IsDrawnAsIgnoredWithTheMark()
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        browser.ToggleIgnored();
        browser.Move(Input.Movement.First);
        browser.ToggleMark(browser.SelectedItem!);

        StyledText row = Format(0);

        Assert.EndsWith("✓ big.bin", TextOf(row));
        Assert.IsTrue(row.Cells.All(cell => cell.Style.Foreground == TerminalColour.Palette(11) && cell.Style.Background == default));
    }

    [TestMethod]
    [DataRow(true, false, "   68.4 KiB  92.1% █████████▏▏     1 big.bin")]
    [DataRow(false, true, "   68.4 KiB █████████▏▏     1  ██        ▏big.bin")]
    [DataRow(true, true, "   68.4 KiB  92.1% █████████▏▏     1  ██        ▏big.bin")]
    public void Format_PercentageAndItemCountBar_AreWhereGduPutsThem(bool showPercentage, bool showCountBar, string expected)
    {
        browser.ChangeColumns(new ListingColumns(false, false, ShowItemCount: true, ShowModificationTime: false));
        browser.Show(FixtureTree.Scan("/work/t"));

        Assert.AreEqual(expected, TextOf(Format(0, new GduTuiOptions { ShowBarPercentage = showPercentage, ShowItemCountBar = showCountBar })));
    }

    [TestMethod]
    public void Format_ItemCountBarWithoutTheColumn_IsNotDrawn()
    {
        browser.ChangeColumns(new ListingColumns(false, false, false, false));
        browser.Show(FixtureTree.Scan("/work/t"));

        Assert.AreEqual("   68.4 KiB █████████▏▏big.bin", TextOf(Format(0, new GduTuiOptions { ShowItemCountBar = true })));
    }

    [TestMethod]
    public void Format_IgnoredRow_HasNoPercentageNorBars()
    {
        browser.ChangeColumns(new ListingColumns(false, false, ShowItemCount: true, ShowModificationTime: false));
        browser.Show(FixtureTree.Scan("/work/t"));
        browser.ToggleIgnored();

        StyledText row = Format(0, new GduTuiOptions { ShowBarPercentage = true, ShowItemCountBar = true });

        Assert.AreEqual("   68.4 KiB   0.0%           ▏     1            ▏big.bin", TextOf(row));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Format_ParentRowWithEveryColumn_IsAlignedWithTheNames(bool useUnicodeBars)
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        browser.Move(Input.Movement.Down);
        browser.OpenSelected();
        GduTuiOptions options = new() { UseUnicodeBars = useUnicodeBars, ShowBarPercentage = true, ShowItemCountBar = true };

        Assert.AreEqual(TextOf(Format(1, options)).IndexOf("/b", StringComparison.Ordinal), TextOf(Format(0, options)).IndexOf("/..", StringComparison.Ordinal));
    }

    // gdu ends on the first with an error of Go's; the second is as measured.
    [TestMethod]
    [DataRow(-500, "      500 B  +Inf% ")]
    [DataRow(-499, "      500 B 50000.0% ")]
    public void Format_ExportWithNegativeSizes_HasABoundedBar(int size, string start)
    {
        string export = $$"""[1,2,{"progname":"gdu"},[{"name":"/l"},{"name":"plus","asize":500,"dsize":500},{"name":"minus","asize":{{size}},"dsize":{{size}}}]]""";
        browser.Show(JsonAnalysisReader.Read(export, false).Root!);

        StyledText row = Format(0, new GduTuiOptions { ShowBarPercentage = true });

        Assert.StartsWith(start, TextOf(row));
        Assert.IsLessThan(10_100, row.Width);
    }

    // gdu draws the same row, and no bar of item counts that add up to nothing.
    [TestMethod]
    public void Format_SizesWhoseSumWrapsAroundBelowNothing_HasAnEmptyBarThatPushesTheNameAway()
    {
        const string Export = """[1,2,{"progname":"gdu"},[{"name":"/l"},{"name":"a","asize":9e18,"dsize":9e18},{"name":"b","asize":9e18,"dsize":9e18}]]""";
        browser.ChangeColumns(default);
        browser.Show(JsonAnalysisReader.Read(Export, false).Root!);

        Assert.AreEqual("    7.8 EiB -2014.6%" + new string(' ', 211) + "▏b", TextOf(Format(0, new GduTuiOptions { ShowBarPercentage = true })));
        Assert.AreEqual("    7.8 EiB [          ] b", TextOf(Format(0, new GduTuiOptions { UseUnicodeBars = false })));
    }

    [TestMethod]
    public void Format_ItemCountsThatAddUpToNothing_HaveAnEmptyBar()
    {
        const string Export = """[1,2,{"progname":"gdu"},[{"name":"/l"},[{"name":"d","gdu_asize":1,"gdu_dsize":1,"items":0}],{"name":"f","asize":5,"dsize":5}]]""";
        browser.ChangeColumns(new ListingColumns(false, false, ShowItemCount: true, ShowModificationTime: false));
        browser.Show(JsonAnalysisReader.Read(Export, false).Root!);

        Assert.EndsWith("     1            ▏f", TextOf(Format(0, new GduTuiOptions { ShowItemCountBar = true })));
    }

    [TestMethod]
    public void Format_ColoursOfTheConfigFile_AreTheNumbersAndDirectories()
    {
        browser.Show(FixtureTree.Scan("/work/t"));

        StyledText row = Format(1, new GduTuiOptions { Colours = new GduTuiColours { RowNumber = "lime", DirectoryName = "#ff00ff" } });

        CellStyle number = new(TerminalColour.Palette(10), IsBold: true);
        Assert.AreEqual(default, row.Cells[0].Style);
        Assert.AreEqual(number, row.Cells[4].Style);
        Assert.AreEqual(new CellStyle(default, IsBold: true), row.Cells[9].Style);
        Assert.AreEqual(number, row.Cells[28].Style);
        Assert.AreEqual(number, row.Cells[30].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.Rgb(0xFF00FF), IsBold: true), row.Cells[^1].Style);
    }

    // As gdu drew them (measured): what is no colour is no tag, so it is shown, and nothing is bold.
    [TestMethod]
    public void Format_ColourThatIsNoTag_IsShownWithoutItsEscapeSequence()
    {
        browser.ChangeColumns(new ListingColumns(false, false, false, false));
        browser.Show(FixtureTree.Scan("/work/t"));

        StyledText row = Format(1, new GduTuiOptions { Colours = new GduTuiColours { RowNumber = "\e[31mX", DirectoryName = "a b" } });

        Assert.AreEqual(" [[31mX::b]   5.9 KiB ▋         ▏[a b::b]/a", TextOf(row));
        Assert.IsTrue(row.Cells.All(cell => cell.Style == default));
    }

    private StyledText Format(int row, GduTuiOptions options) =>
        new ListingRowFormatter(options, new TuiTheme(useColours: true, options.Colours)).Format(browser.Rows[row], browser);

    private StyledText Format(int row, bool useColours = true, bool showSymlinkTarget = false) =>
        new ListingRowFormatter(new GduTuiOptions { ShowSymlinkTarget = showSymlinkTarget }, new TuiTheme(useColours)).Format(browser.Rows[row], browser);

    private static string TextOf(StyledText text) => string.Concat(text.Cells.Select(cell => cell.Text));
}
