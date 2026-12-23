using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// The header of <see cref="FzfHeaderPainter"/>. Rows measured on 2026-12-21 on the screens of the pinned fzf 0.76.0
/// (linux_amd64), as <see cref="FzfSectionCaptures"/> says.
/// </summary>
[TestClass]
public sealed class FzfHeaderPainterTests
{
    [TestMethod]
    [DataRow("--layout=default", "||||  item02|  item01|  H1|  H2|  0/0 ───────────|>")]
    [DataRow("--layout=reverse", ">|  0/0 ───────────|  H1|  H2|  item01|  item02||||")]
    [DataRow("--layout=reverse-list", "  item01|  item02|||||  H1|  H2|  0/0 ───────────|>")]
    [DataRow("--header-first", "||||  item02|  item01|  0/0 ───────────|>|  H1|  H2")]
    [DataRow("--no-input", "||||||  item02|  item01|  H1|  H2")]
    public void Paint_TextAndLines_SitBetweenTheInputAndTheList(string option, string expected)
    {
        string[] rows = WithLines(18, 10, option, "--header=H1\nH2", "--header-lines=2").PaintRows();

        Assert.AreEqual(expected, string.Join('|', rows));
    }

    [TestMethod]
    public void Paint_LinesWithoutText_ReadUpwardsInTheDefaultLayout()
    {
        string[] rows = WithLines(18, 6, "--header-lines=2").PaintRows();

        CollectionAssert.AreEqual(new[] { "", "", "  item02", "  item01", "  0/0 ───────────", ">" }, rows);
    }

    [TestMethod]
    public void Paint_ListWithALeftBorder_LinesUpWithTheListsText()
    {
        string[] rows = WithLines(18, 10, "--list-border", "--header=H", "--header-lines=2", "--header-lines-border").PaintRows();

        Assert.AreEqual("│   item01       │", rows[5]);
        Assert.AreEqual("    H", rows[7]);
    }

    [TestMethod]
    public void Paint_InlineHeader_StartsInsideTheListsBorder()
    {
        string[] rows = new SectionPainting(18, 10, "--list-border", "--header=H", "--header-border=inline").PaintRows();

        Assert.AreEqual("│   H            │", rows[6]);
    }

    [TestMethod]
    [DataRow(1, 3)]
    [DataRow(0, 0)]
    public void Paint_HeaderLinesStillToCome_AreBlankOnTheHeadersBackgroundOnceTheFirstIsRead(int linesRead, int expectedRows)
    {
        // Measured on 2026-12-23 while the input was still being written.
        ScreenFrame frame = new SectionPainting(18, 12, "--color=header-bg:1", "--list-border", "--header-lines=3", "--header-lines-border=inline")
        {
            HeaderLines = [.. Enumerable.Repeat(new FzfListItem("item01"), linesRead)],
        }.Paint().Frame;

        Assert.AreEqual(expectedRows, Enumerable.Range(0, 12).Count(row => frame[row, 12].Style.Background == TerminalColour.FromAnsi(1) && frame[row, 12].Grapheme == " "));
    }

    [TestMethod]
    public void Paint_BillionsOfHeaderLinesStillToCome_BlanksOnlyTheRowsThereAre()
    {
        string[] rows = new SectionPainting(18, 6, "--header-lines=2000000000") { HeaderLines = [new FzfListItem("item01")] }.PaintRows();

        Assert.AreEqual("  item01", rows[3]);
    }

    [TestMethod]
    [DataRow("--header-border=rounded")]
    [DataRow("--header-border=inline")]
    public void Paint_WindowNarrowerThanTheIndent_BlanksTheBorderBesideIt(string border)
    {
        // Measured on 2026-12-23 on 4 columns by 14 rows.
        string[] rows = new SectionPainting(4, 14, "--list-border", "--header=H", border).PaintRows();

        Assert.AreEqual("│", rows[10]);
    }

    [TestMethod]
    public void Paint_ColourLeftOnAtALineEnd_CarriesOnIntoTheNext()
    {
        ScreenFrame frame = new SectionPainting(18, 6, "--header=\u001b[31mred\nstill\u001b[0m not").Paint().Frame;

        Assert.AreEqual(TerminalColour.FromAnsi(1), frame[2, 2].Style.Foreground);
        Assert.AreEqual(TerminalColour.FromAnsi(1), frame[3, 2].Style.Foreground);
        Assert.AreEqual(TerminalColour.FromAnsi(109), frame[3, 8].Style.Foreground);
    }

    [TestMethod]
    public void Paint_MoreTextThanRows_DropsTheFirstLinesWithTheirColours()
    {
        ScreenFrame frame = new SectionPainting(18, 4, "--header=\u001b[31m1\n2\n3").Paint().Frame;

        Assert.AreEqual("  2", frame.RowText(0).TrimEnd());
        Assert.AreEqual("  3", frame.RowText(1).TrimEnd());
        Assert.AreEqual(TerminalColour.FromAnsi(109), frame[0, 2].Style.Foreground);
    }

    [TestMethod]
    [DataRow("a header too long to fit", "  a header too ··")]
    [DataRow("a header too long to fit", "  a header too l··", "--no-scrollbar")]
    public void Paint_LineWiderThanTheRow_IsCut(string header, string expected, params string[] arguments)
    {
        string[] rows = new SectionPainting(18, 6, [.. arguments, "--header=" + header]).PaintRows();

        Assert.AreEqual(expected.TrimEnd(), rows[3]);
    }

    [TestMethod]
    public void Paint_RowTooNarrowForText_DrawsNone()
    {
        string[] rows = new SectionPainting(3, 6, "--header=H").PaintRows();

        Assert.AreEqual(string.Empty, rows[3]);
    }

    private static SectionPainting WithLines(int columns, int rows, params string[] arguments) =>
        new(columns, rows, arguments) { HeaderLines = [new FzfListItem("item01"), new FzfListItem("item02")] };
}
