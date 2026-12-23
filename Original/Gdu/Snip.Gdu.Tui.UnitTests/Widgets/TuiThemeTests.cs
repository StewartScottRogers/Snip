using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

/// <summary>Which colours of the config file count where, as gdu 6.0.0 drew them in a pseudo-terminal.</summary>
[TestClass]
public sealed class TuiThemeTests
{
    private static readonly TerminalColour White = TerminalColour.Palette(15);

    private static readonly GduTuiColours Colours = new()
    {
        HeaderText = "red",
        HeaderBackground = "#010203",
        FooterText = "yellow",
        FooterBackground = "#040506",
        FooterNumber = "lime",
        SelectedRowText = "black",
        SelectedRowBackground = "aqua",
        MarkedRowText = "black",
        MarkedRowBackground = "orange",
        RowNumber = "lime",
        DirectoryName = "a b",
    };

    [TestMethod]
    public void Colours_AreGdusUnlessTheConfigFileSaysOtherwise()
    {
        TuiTheme theme = new(useColours: true);

        CellStyle bar = new(TerminalColour.Rgb(0x000000), TerminalColour.Rgb(0x2479D0));
        Assert.AreEqual((bar, bar), (theme.Header, theme.Footer));
        Assert.AreEqual(("[#000000:#2479D0:-]", "[#FFFFFF:#2479D0:b]"), (theme.FooterTextTag, theme.FooterNumberTag));
        Assert.AreEqual(("[#e67100::b]", "[#3498db::b]"), (theme.RowNumberTag, theme.DirectoryNameTag));
        Assert.AreEqual(new CellStyle(White, TerminalColour.Palette(2), IsBold: true), theme.SelectedRow);
        Assert.AreEqual(new CellStyle(White, TerminalColour.Palette(12)), theme.MarkedRow);
    }

    [TestMethod]
    public void Colours_OfTheConfigFile_AreAllTaken()
    {
        TuiTheme theme = new(useColours: true, Colours);

        Assert.AreEqual(new CellStyle(TerminalColour.Palette(9), TerminalColour.Rgb(0x010203)), theme.Header);
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(11), TerminalColour.Rgb(0x040506)), theme.Footer);
        Assert.AreEqual(("[yellow:#040506:-]", "[lime:#040506:b]"), (theme.FooterTextTag, theme.FooterNumberTag));
        Assert.AreEqual(("[lime::b]", "[a b::b]"), (theme.RowNumberTag, theme.DirectoryNameTag));
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(0), TerminalColour.Palette(14), IsBold: true), theme.SelectedRow);
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(0), TerminalColour.Rgb(0xFFA500)), theme.MarkedRow);
    }

    [TestMethod]
    public void Colours_WithNoColor_AreStillTheHeadersTheFootersAndTheMarkedRows()
    {
        TuiTheme coloured = new(useColours: true, Colours);
        TuiTheme theme = new(useColours: false, Colours);

        Assert.AreEqual((coloured.Header, coloured.Footer, coloured.MarkedRow), (theme.Header, theme.Footer, theme.MarkedRow));
        Assert.AreEqual(("[black:white:-]", "[black:white:b]"), (theme.FooterTextTag, theme.FooterNumberTag));
        Assert.AreEqual((TuiTheme.BoldTag, TuiTheme.BoldTag), (theme.RowNumberTag, theme.DirectoryNameTag));
        Assert.AreEqual(new CellStyle(White, TerminalColour.Palette(8), IsBold: true), theme.SelectedRow);
    }
}
