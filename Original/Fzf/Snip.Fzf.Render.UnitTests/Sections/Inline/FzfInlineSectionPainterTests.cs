using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections.Inline;

/// <summary>
/// The separators, labels and side colours <see cref="FzfInlineSectionPainter"/> draws. Measured on 2026-12-23 on the screens of
/// the pinned fzf 0.76.0 (linux_amd64), as <see cref="FzfInlineSectionCaptures"/> says.
/// </summary>
[TestClass]
public sealed class FzfInlineSectionPainterTests
{
    private const string Colours = "--color=header-border:2,footer-border:4,header-label:7,footer-label:8,list-border:6,list-label:9,header-bg:1,footer-bg:3";

    [TestMethod]
    [DataRow("--layout=default", "--header=H|--header-border=inline|--header-label=HL", "├────HL────┤", 6, 7, 2)]
    [DataRow("--layout=reverse", "--header=H|--header-border=inline|--header-label=HL", "├────HL────┤", 4, 3, 2)]
    [DataRow("--layout=default", "--header-lines=1|--header-lines-border=inline|--header-label=HL", "├──────────┤", 6, 7, 2)]
    [DataRow("--layout=reverse", "--header-lines=1|--header-lines-border=inline|--header-label=HL", "├──────────┤", 4, 3, 2)]
    [DataRow("--layout=default", "--footer=F|--footer-border=inline|--footer-label=FL", "├────FL────┤", 2, 1, 4)]
    [DataRow("--layout=reverse", "--footer=F|--footer-border=inline|--footer-label=FL", "├────FL────┤", 8, 9, 4)]
    public void Paint_OneInlineSection_JoinsItsSeparatorAndColoursItsSides(string layout, string options, string separator, int separatorRow, int textRow, int colour)
    {
        ScreenFrame frame = Paint(12, 11, [layout, "--list-border", Colours, .. options.Split('|')]);

        TerminalColour expected = TerminalColour.FromAnsi((byte)colour);
        int listRow = (2 * separatorRow) - textRow;
        Assert.AreEqual(separator, frame.RowText(separatorRow));
        Assert.AreEqual(expected, frame[separatorRow, 0].Style.Foreground);
        Assert.AreEqual(expected, frame[separatorRow, 11].Style.Foreground);
        Assert.AreEqual(expected, frame[textRow, 0].Style.Foreground);
        Assert.AreEqual(expected, frame[textRow, 11].Style.Foreground);
        Assert.AreEqual(TerminalColour.FromAnsi(6), frame[listRow, 0].Style.Foreground);
        Assert.AreEqual(TerminalColour.FromAnsi(6), frame[listRow, 11].Style.Foreground);
    }

    [TestMethod]
    [DataRow("--list-border=sharp", "├──────────┤", "├──────────┤")]
    [DataRow("--list-border=bold", "┣━━━━━━━━━━┫", "┣━━━━━━━━━━┫")]
    [DataRow("--list-border=double", "╠══════════╣", "╠══════════╣")]
    [DataRow("--list-border=dashed", "├╶╶╶╶╶╶╶╶╶╶┤", "├╶╶╶╶╶╶╶╶╶╶┤")]
    [DataRow("--list-border=block", "▌▄▄▄▄▄▄▄▄▄▄▐", "▌▀▀▀▀▀▀▀▀▀▀▐")]
    [DataRow("--list-border=thinblock", "▏▁▁▁▁▁▁▁▁▁▁▕", "▏▔▔▔▔▔▔▔▔▔▔▕")]
    [DataRow("--list-border=horizontal", "────────────", "────────────")]
    [DataRow("--list-border|--no-unicode", "+----------+", "+----------+")]
    public void Paint_EveryListBorderThatHoldsInlineSections_DrawsTheSeparatorNearestTheList(string border, string aboveTheList, string belowTheList)
    {
        ScreenFrame frame = Paint(12, 11, [.. border.Split('|'), "--header=H", "--header-border=inline", "--footer=F", "--footer-border=inline"]);

        Assert.AreEqual(aboveTheList, frame.RowText(2));
        Assert.AreEqual(belowTheList, frame.RowText(6));
    }

    [TestMethod]
    [DataRow(14, "--footer-label=ラベルラベルラベル", "ラベルラベル··")]
    [DataRow(12, "--footer-label=abcdefghijklmnop", "abcdefghij··")]
    [DataRow(12, "--footer-label=abcdefghijklm|--footer-label-pos=2", "abcdefghij··")]
    [DataRow(12, "--footer-label=abcdefghijklmnop|--footer-label-pos=2", "├──────────·")]
    public void Paint_LabelWiderThanTheFrame_IsCutWhereFzfsCursorStarts(int columns, string label, string separator)
    {
        ScreenFrame frame = Paint(columns, 9, ["--list-border", "--footer=F", "--footer-border=inline", .. label.Split('|')]);

        Assert.AreEqual(separator, frame.RowText(2));
    }

    [TestMethod]
    public void Paint_OuterSectionWithoutRoom_LeavesTheListsBorderLineButColoursItsLabel()
    {
        ScreenFrame frame = Paint(20, 8, "--layout=reverse-list", Colours, "--list-border", "--list-label=LL", "--header-lines=2", "--header-lines-border=inline", "--footer=F", "--footer-border=inline");

        Assert.AreEqual("╭────────LL────────╮", frame.RowText(0));
        Assert.AreEqual(TerminalColour.FromAnsi(6), frame[0, 0].Style.Foreground);
        Assert.AreEqual(TerminalColour.FromAnsi(9), frame[0, 9].Style.Foreground);
        Assert.AreEqual(TerminalColour.FromAnsi(3), frame[0, 9].Style.Background);
        Assert.AreEqual("├──────────────────┤", frame.RowText(3));
        Assert.AreEqual(TerminalColour.FromAnsi(2), frame[1, 0].Style.Foreground);
    }

    private static ScreenFrame Paint(int columns, int rows, params string[] options) =>
        new SectionPainting(columns, rows, options) { HeaderLines = [new FzfListItem("item01"), new FzfListItem("item02")] }.Paint().Frame;
}
