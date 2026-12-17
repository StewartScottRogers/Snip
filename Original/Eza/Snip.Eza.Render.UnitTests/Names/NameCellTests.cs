using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Names;

namespace Snip.Eza.Render.UnitTests.Names;

[TestClass]
public sealed class NameCellTests
{
    private const string Root = "/t";
    private static readonly AnsiStyle Directory = new(AnsiAttributes.Bold, "34");
    private static readonly AnsiStyle Build = new(AnsiAttributes.Bold | AnsiAttributes.Underline, "33");

    private static EntryName File(string name) => new(name, EntryKind.File, Root + "/" + name, Root + "/" + name);

    private static NameSettings Settings(bool icons = false, uint spacing = 1, bool classify = false, bool quote = true, bool hyperlink = false, AbsoluteMode absolute = AbsoluteMode.Off) =>
        new(icons, spacing, classify, quote, hyperlink, absolute);

    [TestMethod]
    public void Render_DefaultSettings_PrintsTheName()
    {
        GridCell cell = NameCell.Render(File("a.txt"), NameSettings.Default, AnsiStyle.Plain);

        Assert.AreEqual(new GridCell("a.txt", 5), cell);
    }

    [TestMethod]
    [DataRow(true, "'has space.txt'", 15)]
    [DataRow(false, "has space.txt", 13)]
    public void Render_NameWithSpace_QuotesUnlessNoQuotes(bool quote, string expected, int width)
    {
        GridCell cell = NameCell.Render(File("has space.txt"), Settings(quote: quote), AnsiStyle.Plain);

        Assert.AreEqual(new GridCell(expected, width), cell);
    }

    [TestMethod]
    public void Render_IconsAlways_PrintsIconAndOneSpace()
    {
        GridCell cell = NameCell.Render(File("a.txt"), Settings(icons: true), AnsiStyle.Plain);

        Assert.AreEqual(new GridCell("\uF15C a.txt", 7), cell);
    }

    [TestMethod]
    [DataRow(0u, "\uF15Ca.txt", 6)]
    [DataRow(3u, "\uF15C   a.txt", 9)]
    public void Render_IconSpacing_PrintsThatManySpaces(uint spacing, string expected, int width)
    {
        GridCell cell = NameCell.Render(File("a.txt"), Settings(icons: true, spacing: spacing), AnsiStyle.Plain);

        Assert.AreEqual(new GridCell(expected, width), cell);
    }

    [TestMethod]
    public void Render_ColouredWithIconAndClassify_MatchesEza()
    {
        EntryName dir = new("dir", EntryKind.Directory, Root + "/dir", Root + "/dir") { IsEmptyDirectory = true };

        GridCell cell = NameCell.Render(dir, Settings(icons: true, classify: true), Directory);

        Assert.AreEqual(new GridCell("\u001b[34m\uF115 \u001b[1mdir\u001b[0m/", 6), cell);
    }

    [TestMethod]
    public void Render_BuildFileWithIcon_SwitchesToBoldUnderline()
    {
        GridCell cell = NameCell.Render(File("Cargo.toml"), Settings(icons: true), Build);

        Assert.AreEqual("\u001b[33m\uE68B \u001b[1;4mCargo.toml\u001b[0m", cell.Text);
    }

    [TestMethod]
    public void Render_IconSpacingTwoColoured_PaintsTheSpacesInTheIconStyle()
    {
        GridCell cell = NameCell.Render(File("Cargo.toml"), Settings(icons: true, spacing: 2), Build);

        Assert.AreEqual("\u001b[33m\uE68B  \u001b[1;4mCargo.toml\u001b[0m", cell.Text);
    }

    [TestMethod]
    public void Render_BackgroundAndForeground_IconTakesTheBackgroundAsForeground()
    {
        EntryName sub = new("sub", EntryKind.Directory, Root + "/sub", Root + "/sub");

        GridCell cell = NameCell.Render(sub, Settings(icons: true), new AnsiStyle(AnsiAttributes.Bold, "34", "41"));

        Assert.AreEqual("\u001b[31m\uE5FF \u001b[1;41;34msub\u001b[0m", cell.Text);
    }

    [TestMethod]
    public void Render_BackgroundOnly_ResetsBeforeTheName()
    {
        EntryName sub = new("sub", EntryKind.Directory, Root + "/sub", Root + "/sub");

        GridCell cell = NameCell.Render(sub, Settings(icons: true), new AnsiStyle(AnsiAttributes.Bold, null, "41"));

        Assert.AreEqual("\u001b[31m\uE5FF \u001b[0m\u001b[1;41msub\u001b[0m", cell.Text);
    }

    [TestMethod]
    public void Render_ExtendedBackground_IconTakesItAsAnExtendedForeground()
    {
        GridCell cell = NameCell.Render(File("a.txt"), Settings(icons: true), new AnsiStyle(AnsiAttributes.None, null, "48;5;208"));

        Assert.AreEqual("\u001b[38;5;208m\uF15C \u001b[0m\u001b[48;5;208ma.txt\u001b[0m", cell.Text);
    }

    [TestMethod]
    public void Render_ColouredWithoutIcon_PaintsTheName()
    {
        GridCell cell = NameCell.Render(File("Cargo.toml"), NameSettings.Default, Build);

        Assert.AreEqual(new GridCell("\u001b[1;4;33mCargo.toml\u001b[0m", 10), cell);
    }

    [TestMethod]
    public void Render_HyperlinkPlain_WrapsTheName()
    {
        EntryName entry = new("a.txt", EntryKind.File, @"C:\Users\S R\a.txt", @"\\?\C:\Users\S R\a.txt");

        GridCell cell = NameCell.Render(entry, Settings(hyperlink: true), AnsiStyle.Plain);

        Assert.AreEqual(new GridCell("\u001b]8;;file://C:\\Users\\S%20R\\a.txt\u001b\\a.txt\u001b]8;;\u001b\\", 5), cell);
    }

    [TestMethod]
    public void Render_HyperlinkColoured_PaintsInsideTheLink()
    {
        GridCell cell = NameCell.Render(File("Cargo.toml"), Settings(hyperlink: true), Build);

        Assert.AreEqual("\u001b]8;;file:///t/Cargo.toml\u001b\\\u001b[1;4;33mCargo.toml\u001b[0m\u001b]8;;\u001b\\", cell.Text);
    }

    [TestMethod]
    public void Render_HyperlinkIconColouredClassified_ResetsTheIconBeforeTheLink()
    {
        EntryName sub = new("sub", EntryKind.Directory, Root + "/sub", Root + "/sub");

        GridCell cell = NameCell.Render(sub, Settings(icons: true, classify: true, hyperlink: true), Directory);

        Assert.AreEqual("\u001b[34m\uE5FF \u001b[0m\u001b]8;;file:///t/sub\u001b\\\u001b[1;34msub\u001b[0m\u001b]8;;\u001b\\/", cell.Text);
        Assert.AreEqual(6, cell.DisplayWidth);
    }

    [TestMethod]
    public void Render_HyperlinkIconPlain_PutsTheIconOutsideTheLink()
    {
        GridCell cell = NameCell.Render(File("a.txt"), Settings(icons: true, hyperlink: true), AnsiStyle.Plain);

        Assert.AreEqual("\uF15C \u001b]8;;file:///t/a.txt\u001b\\a.txt\u001b]8;;\u001b\\", cell.Text);
    }

    [TestMethod]
    [DataRow(AbsoluteMode.On, "'C:\\Users\\S R\\link.txt'")]
    [DataRow(AbsoluteMode.Follow, "'\\\\?\\C:\\Users\\S R\\a.txt'")]
    [DataRow(AbsoluteMode.Off, "link.txt")]
    public void Render_Absolute_PrintsThePathQuoted(AbsoluteMode absolute, string expected)
    {
        EntryName link = new("link.txt", EntryKind.Symlink, @"C:\Users\S R\link.txt", @"\\?\C:\Users\S R\a.txt");

        GridCell cell = NameCell.Render(link, Settings(absolute: absolute), AnsiStyle.Plain);

        Assert.AreEqual(expected, cell.Text);
    }

    [TestMethod]
    public void Render_AbsoluteNoQuotes_PrintsThePathBare()
    {
        EntryName entry = new("in.txt", EntryKind.File, "/t/S R/in.txt", "/t/S R/in.txt");

        GridCell cell = NameCell.Render(entry, Settings(quote: false, absolute: AbsoluteMode.On), AnsiStyle.Plain);

        Assert.AreEqual(new GridCell("/t/S R/in.txt", 13), cell);
    }

    [TestMethod]
    public void Render_SymlinkToDirectory_TakesTheTargetsIconAndTheLinksColour()
    {
        EntryName link = new("dlink", EntryKind.Symlink, Root + "/dlink", Root + "/sub") { IconKind = EntryKind.Directory };

        GridCell cell = NameCell.Render(link, Settings(icons: true, classify: true), new AnsiStyle(AnsiAttributes.None, "36"));

        Assert.AreEqual("\u001b[36m\uE5FF dlink\u001b[0m@", cell.Text);
    }

    [TestMethod]
    public void Render_LinkShownWithTarget_TakesTheTargetsMark()
    {
        EntryName link = new("dlink", EntryKind.Symlink, Root + "/dlink", Root + "/sub") { ClassifyKind = EntryKind.Directory };

        GridCell cell = NameCell.Render(link, Settings(classify: true), AnsiStyle.Plain);

        Assert.AreEqual("dlink/", cell.Text);
    }

    [TestMethod]
    public void Render_ExecutableClassified_MarksIt()
    {
        EntryName run = File("run") with { IsExecutable = true };

        GridCell cell = NameCell.Render(run, Settings(classify: true), AnsiStyle.Plain);

        Assert.AreEqual(new GridCell("run*", 4), cell);
    }

    [TestMethod]
    public void Render_BoldOnlyWithIcon_LeavesTheIconPlain()
    {
        GridCell cell = NameCell.Render(File("a.txt"), Settings(icons: true), new AnsiStyle(AnsiAttributes.Bold));

        Assert.AreEqual("\uF15C \u001b[1ma.txt\u001b[0m", cell.Text);
    }

    [TestMethod]
    public void Render_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => NameCell.Render(null!, NameSettings.Default, AnsiStyle.Plain));
        Assert.ThrowsExactly<ArgumentNullException>(() => NameCell.Render(File("a"), null!, AnsiStyle.Plain));
        Assert.ThrowsExactly<ArgumentNullException>(() => NameCell.Render(File("a"), NameSettings.Default, null!));
    }
}
