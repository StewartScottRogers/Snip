using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Render.Theme.FzfStylesMeasured;
using A = Snip.Fzf.Terminal.Model.CellAttributes;

namespace Snip.Fzf.Render.List;

[TestClass]
public sealed class FzfSingleLineRowPainterTests
{
    private const string Alphabet = "abcdefghijklmnopqrstuvwxyz";

    [TestMethod]
    public void Paint_MarkedRowsWithMulti_DrawsTheMarkerBesideEach()
    {
        FzfListView view = new(
            [new FzfListItem("a") { IsSelected = true }, new FzfListItem("b") { IsSelected = true }, new FzfListItem("c")],
            1);
        FzfStyles styles = ListPainting.StylesOf("--multi");

        ScreenFrame frame = ListPainting.Paint(view, 4, 3, "--multi", "--layout=reverse-list");

        Assert.AreEqual("▌┃a \n▌┃b \n▌ c ", frame.ToString());
        Assert.AreEqual(styles.Marker, frame[0, 1].Style);
        Assert.AreEqual(styles.SelectedText, frame[0, 2].Style);
        Assert.AreEqual(styles.CurrentMarker, frame[1, 1].Style);
        Assert.AreEqual(CellStyle.Default, frame[2, 1].Style);
    }

    [TestMethod]
    [DataRow(new[] { 0 }, "X.....", DisplayName = "start")]
    [DataRow(new[] { 2, 3 }, "..XX..", DisplayName = "middle")]
    [DataRow(new[] { 5 }, ".....X", DisplayName = "end")]
    public void Paint_MatchPositions_HighlightThoseCharacters(int[] positions, string highlighted)
    {
        FzfStyles styles = ListPainting.StylesOf();

        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem("abcdef") { MatchPositions = positions }, 10, false);

        Assert.AreEqual("▌ abcdef  ", frame.RowText(0));
        for (int index = 0; index < highlighted.Length; index++)
        {
            Assert.AreEqual(highlighted[index] == 'X' ? styles.Match : styles.ListText, frame[0, 2 + index].Style, $"character {index}");
        }
    }

    [TestMethod]
    public void Paint_CurrentLineMatch_UsesTheCurrentMatchStyle()
    {
        FzfStyles styles = ListPainting.StylesOf();

        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem("abc") { MatchPositions = [1] }, 6, true);

        Assert.AreEqual(styles.CurrentText, frame[0, 2].Style);
        Assert.AreEqual(styles.CurrentMatch, frame[0, 3].Style);
    }

    [TestMethod]
    public void Paint_WideCharacterThatFitsAtTheRightEdge_TakesTheLastTwoColumns()
    {
        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem("ab日"), 6, false);

        Assert.AreEqual(new ScreenCell("日", 2, CellStyle.Default), frame[0, 4]);
        Assert.AreEqual(ScreenCell.Continuation, frame[0, 5]);
    }

    [TestMethod]
    public void Paint_WideCharacterPastTheRightEdge_IsCutBehindTheEllipsis()
    {
        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem("ab日本"), 7, false);

        Assert.AreEqual("▌ ab·· ", frame.RowText(0));
    }

    [TestMethod]
    [DataRow(new[] { 20 }, "▌ ··qrstuvwxyz", DisplayName = "match near the end: the left is cut")]
    [DataRow(new[] { 1 }, "▌ abcdefghij··", DisplayName = "match near the start: the right is cut")]
    public void Paint_LongLine_ScrollsToShowTheMatch(int[] positions, string row)
    {
        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem(Alphabet) { MatchPositions = positions }, 14, false);

        Assert.AreEqual(row, frame.RowText(0));
    }

    [TestMethod]
    public void Paint_LongLineMatchedInTheMiddle_CutsBothEnds()
    {
        FzfStyles styles = ListPainting.StylesOf();

        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem(Alphabet + "0123456789ABCD") { MatchPositions = [20] }, 14, false);

        Assert.AreEqual("▌ ··rstuvwxy··", frame.RowText(0));
        Assert.AreEqual(styles.Match, frame[0, 7].Style);
    }

    [TestMethod]
    public void Paint_LongLineWithNoHscroll_CutsTheRightEndEvenPastTheMatch()
    {
        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem(Alphabet) { MatchPositions = [20] }, 14, false, "--no-hscroll");

        Assert.AreEqual("▌ abcdefghij··", frame.RowText(0));
    }

    [TestMethod]
    public void Paint_KeepRightWithoutMatchPositions_ShowsTheRightEnd()
    {
        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem(Alphabet), 14, false, "--keep-right");

        Assert.AreEqual("▌ ··qrstuvwxyz", frame.RowText(0));
    }

    [TestMethod]
    public void Paint_KeepRightWithMatchPositions_ScrollsToTheMatch()
    {
        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem(Alphabet) { MatchPositions = [1] }, 14, false, "--keep-right");

        Assert.AreEqual("▌ abcdefghij··", frame.RowText(0));
    }

    [TestMethod]
    [DataRow("8", "▌ a       b   ")]
    [DataRow("2", "▌ a b         ")]
    public void Paint_Tabs_ExpandToTheTabStop(string tabstop, string row)
    {
        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem("a\tb"), 14, false, $"--tabstop={tabstop}");

        Assert.AreEqual(row, frame.RowText(0));
    }

    [TestMethod]
    public void Paint_LongLineWithTabsCutLeft_DropsTheTabsWithTheirStops()
    {
        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem("ab\tcdefghijklmnop"), 10, false, "--keep-right", "--tabstop=4");

        Assert.AreEqual("▌ ··klmnop", frame.RowText(0));
    }

    [TestMethod]
    public void Paint_AnsiText_DrawsItsColours()
    {
        FzfStyles styles = ListPainting.StylesOf("--ansi");

        ScreenFrame frame = ListPainting.PaintOne(FzfListItem.FromAnsi("x\u001b[1;31mred\u001b[0my"), 8, false, "--ansi");

        Assert.AreEqual("▌ xredy ", frame.RowText(0));
        Assert.AreEqual(styles.ListText, frame[0, 2].Style);
        Assert.AreEqual(Style(Ansi(1), A.Bold), frame[0, 3].Style);
        Assert.AreEqual(styles.ListText, frame[0, 6].Style);
    }

    [TestMethod]
    public void Paint_AnsiTextWithNoColor_KeepsOnlyTheAttributes()
    {
        ScreenFrame frame = ListPainting.PaintOne(FzfListItem.FromAnsi("\u001b[1;31mred"), 6, false, "--ansi", "--no-color");

        Assert.AreEqual(Style(Default, A.Bold), frame[0, 2].Style);
    }

    [TestMethod]
    public void Paint_MatchOverAnsiBackgroundWithDefaultHighlight_KeepsTheTextsColours()
    {
        FzfListItem item = FzfListItem.FromAnsi("\u001b[42mfoo") with { MatchPositions = [0] };

        ScreenFrame frame = ListPainting.PaintOne(item, 6, false, "--ansi", "--color=hl:-1");

        Assert.AreEqual(Style(Default, Ansi(2)), frame[0, 2].Style);
    }

    [TestMethod]
    public void Paint_AnsiTextErasedUnderABackground_FillsTheLine()
    {
        ScreenFrame frame = ListPainting.PaintOne(FzfListItem.FromAnsi("\e[42mab\e[K"), 6, true, "--ansi", "--highlight-line");

        Assert.AreEqual(Style(Default, Ansi(2)), frame[0, 4].Style);
        Assert.AreEqual(Style(Default, Ansi(2)), frame[0, 5].Style);
    }

    [TestMethod]
    public void Paint_PointerAndMarkerFromOptions_TakeTheirWidths()
    {
        FzfListView view = new([new FzfListItem("a") { IsSelected = true }, new FzfListItem("b")], 1);

        ScreenFrame frame = ListPainting.Paint(view, 6, 2, "--multi", "--pointer=>>", "--marker=*", "--layout=reverse");

        Assert.AreEqual("▌ *a  \n>> b  ", frame.ToString());
    }

    [TestMethod]
    public void Paint_EmptyPointer_LeavesNoPointerColumn()
    {
        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem("a"), 3, true, "--pointer=");

        Assert.AreEqual(" a ", frame.RowText(0));
    }

    [TestMethod]
    public void Paint_NoUnicode_DrawsAsciiSignsAndAReversedGutter()
    {
        FzfListView view = new([new FzfListItem("a"), new FzfListItem(Alphabet) { IsSelected = true }], 0);
        FzfStyles styles = ListPainting.StylesOf("--no-unicode");

        ScreenFrame frame = ListPainting.Paint(view, 8, 2, "--multi", "--no-unicode", "--layout=reverse");

        Assert.AreEqual("> a     \n >abcd..", frame.ToString());
        Assert.AreEqual(styles.AltPointerBlank, frame[1, 0].Style);
    }

    [TestMethod]
    public void Paint_GutterOnEvenRowWhenReversed_UsesThePointerBlank()
    {
        FzfStyles styles = ListPainting.StylesOf("--no-unicode");

        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem("a"), 4, false, "--no-unicode");

        Assert.AreEqual(styles.PointerBlank, frame[0, 0].Style);
    }

    [TestMethod]
    public void Paint_OddRowGutter_UsesTheAlternateGutter()
    {
        FzfListView view = new([new FzfListItem("a"), new FzfListItem("b")], -1);
        FzfStyles styles = ListPainting.StylesOf("--color=alt-gutter:52");

        ScreenFrame frame = ListPainting.Paint(view, 4, 2, "--layout=reverse", "--color=alt-gutter:52");

        Assert.AreEqual(styles.Gutter, frame[0, 0].Style);
        Assert.AreEqual(styles.AltGutter, frame[1, 0].Style);
    }

    [TestMethod]
    public void Paint_HighlightLine_FillsTheCurrentAndSelectedLines()
    {
        FzfListView view = new([new FzfListItem("a"), new FzfListItem("b") { IsSelected = true }, new FzfListItem("c")], 0);
        FzfStyles styles = ListPainting.StylesOf("--highlight-line");

        ScreenFrame frame = ListPainting.Paint(view, 5, 3, "--multi", "--highlight-line", "--layout=reverse");

        Assert.AreEqual(styles.CurrentText, frame[0, 4].Style);
        Assert.AreEqual(styles.SelectedText, frame[1, 4].Style);
        Assert.AreEqual(CellStyle.Default, frame[2, 4].Style);
    }

    [TestMethod]
    public void Paint_AltBackground_ColoursEveryOtherLinesText()
    {
        FzfListView view = new([new FzfListItem("a"), new FzfListItem("b"), new FzfListItem("c") { IsSelected = true }, new FzfListItem("d") { IsSelected = true }], -1);
        string[] arguments = ["--multi", "--layout=reverse", "--color=alt-bg:238"];

        ScreenFrame frame = ListPainting.Paint(view, 4, 4, arguments);

        Assert.AreEqual(Style(Default), frame[0, 2].Style);
        Assert.AreEqual(Style(Default, Ansi(238)), frame[1, 2].Style);
        Assert.AreEqual(Style(Default), frame[1, 3].Style);
        Assert.AreEqual(Style(Default, Ansi(238)), frame[3, 2].Style);
    }

    [TestMethod]
    public void Paint_AltBackgroundWithHighlightLine_FillsAlternateLines()
    {
        FzfListView view = new([new FzfListItem("a"), new FzfListItem("b")], -1);

        ScreenFrame frame = ListPainting.Paint(view, 4, 2, "--layout=reverse", "--highlight-line", "--color=alt-bg:238");

        Assert.AreEqual(Style(Default), frame[0, 3].Style);
        Assert.AreEqual(Style(Default, Ansi(238)), frame[1, 3].Style);
    }

    [TestMethod]
    public void Paint_SelectedLineWithItsOwnBackground_IsNotAlternate()
    {
        FzfListView view = new([new FzfListItem("a"), new FzfListItem("b") { IsSelected = true }], -1);

        ScreenFrame frame = ListPainting.Paint(view, 4, 2, "--multi", "--layout=reverse", "--color=alt-bg:238,selected-bg:52");

        Assert.AreEqual(Ansi(52), frame[1, 2].Style.Background);
    }

    [TestMethod]
    public void Paint_SelectedCurrentLine_MergesSelectedAndCurrentAttributes()
    {
        FzfListItem item = new("a") { IsSelected = true };

        ScreenFrame frame = ListPainting.PaintOne(item, 4, true, "--multi", "--color=selected-fg:underline");

        Assert.AreEqual(Style(Ansi(254), Ansi(236), A.Bold | A.Underline), frame[0, 2].Style);
    }

    [TestMethod]
    public void Paint_NthFields_TakeTheNthAttributes()
    {
        FzfListItem item = new("ab cd") { NthRanges = [new FzfRuneRange(3, 5)], MatchPositions = [4] };
        FzfListView view = new([item], -1) { NthCoversWholeLine = false };
        FzfStyles styles = ListPainting.StylesOf("--color=nth:underline");

        ScreenFrame frame = ListPainting.Paint(view, 8, 1, "--color=nth:underline");

        Assert.AreEqual(styles.ListText, frame[0, 2].Style);
        Assert.AreEqual(styles.ListText with { Attributes = A.Underline }, frame[0, 5].Style);
        Assert.AreEqual(styles.Match with { Attributes = A.Underline }, frame[0, 6].Style);
    }

    [TestMethod]
    public void Paint_NthRegularOverTheWholeLine_ReplacesTheLinesAttributes()
    {
        FzfListView view = new([new FzfListItem("ab")], -1);
        Assert.AreEqual(A.Bold, ListPainting.StylesOf("--color=fg:bold").ListText.Attributes);

        ScreenFrame frame = ListPainting.Paint(view, 5, 1, "--color=fg:bold,nth:regular");

        Assert.AreEqual(Style(Default), frame[0, 2].Style);
    }

    [TestMethod]
    public void Paint_NoColumnsForText_DrawsOnlyTheSigns()
    {
        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem("abc"), 2, true);

        Assert.AreEqual("▌ ", frame.RowText(0));
    }

    [TestMethod]
    public void Paint_EllipsisWiderThanTheColumns_IsCut()
    {
        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem("abc"), 3, false);

        Assert.AreEqual("▌ ·", frame.RowText(0));
    }

    [TestMethod]
    public void Paint_MatchOnCombinedCharacter_HighlightsTheWholeGrapheme()
    {
        FzfStyles styles = ListPainting.StylesOf();

        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem("e\u0301x") { MatchPositions = [0] }, 5, false);

        Assert.AreEqual(new ScreenCell("e\u0301", 1, styles.Match), frame[0, 2]);
        Assert.AreEqual(styles.ListText, frame[0, 3].Style);
    }

    [TestMethod]
    public void Paints_AnyRow_IsTrue()
    {
        FzfListView view = new([new FzfListItem("a")], 0);

        bool paints = new FzfSingleLineRowPainter().Paints(new FzfListRow(view.Items[0], 0, 0, new FzfListArea(0, 0, 1, 3), view, FzfListSettings.Default, FzfStylesMeasured.Dark256));

        Assert.IsTrue(paints);
    }

    [TestMethod]
    public void Paint_RepeatedMatchPosition_HighlightsItOnce()
    {
        FzfStyles styles = ListPainting.StylesOf();

        ScreenFrame frame = ListPainting.PaintOne(new FzfListItem("abc") { MatchPositions = [2, 1, 1] }, 6, false);

        Assert.AreEqual(styles.ListText, frame[0, 2].Style);
        Assert.AreEqual(styles.Match, frame[0, 3].Style);
        Assert.AreEqual(styles.Match, frame[0, 4].Style);
    }
}
