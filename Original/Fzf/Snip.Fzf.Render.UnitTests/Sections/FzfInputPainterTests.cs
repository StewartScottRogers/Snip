using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Output;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// The input line of <see cref="FzfInputPainter"/>. Rows and cursors measured on 2026-12-21 on the screens of the pinned
/// fzf 0.76.0 (linux_amd64), as <see cref="FzfSectionCaptures"/> says. The dimmed query of a blocked input was not on
/// them and follows <c>printPrompt</c> in <c>src/terminal.go</c>.
/// </summary>
[TestClass]
public sealed class FzfInputPainterTests
{
    private const int Bottom = 7;
    private const string LongQuery = "abcdefghijklmnopqrstuvwxyz0123456789ABCDEFGHIJ";
    private const string WideQuery = "日本語の文字列が右端で切れる行です";

    [TestMethod]
    [DataRow("", 0, 0, "> ", 2, 0)]
    [DataRow("xy", 2, 0, "> xy", 4, 0)]
    [DataRow("xy", 1, 0, "> xy", 3, 0)]
    [DataRow(LongQuery, 46, 0, "> tuvwxyz0123456789ABCDEFGHIJ", 29, 19)]
    [DataRow(LongQuery, 0, 19, "> abcdefghijklmnopqrstuvwxyz0", 2, 0)]
    [DataRow(LongQuery, 41, 18, "> stuvwxyz0123456789ABCDEFGHI", 25, 18)]
    [DataRow(WideQuery, 17, 0, "> 文字列が右端で切れる行です", 28, 4)]
    public void Paint_Query_ScrollsToTheCursor(string query, int cursor, int offset, string expectedRow, int cursorColumn, int expectedOffset)
    {
        SectionPainting painting = new(30, 8) { Input = new FzfInputView(query, cursor) { HorizontalOffset = offset } };

        (ScreenFrame frame, FzfPaintedInput input) = painting.Paint();

        Assert.AreEqual(expectedRow.TrimEnd(), frame.RowText(Bottom).TrimEnd());
        Assert.AreEqual(new FrameCursor(Bottom, cursorColumn), input.Cursor);
        Assert.AreEqual(expectedOffset, input.HorizontalOffset);
    }

    [TestMethod]
    public void Paint_ReverseLayout_DrawsOnTheTopRow()
    {
        (ScreenFrame frame, FzfPaintedInput input) = new SectionPainting(30, 8, "--layout=reverse") { Input = new FzfInputView("q", 1) }.Paint();

        Assert.AreEqual("> q", frame.RowText(0).TrimEnd());
        Assert.AreEqual(new FrameCursor(0, 3), input.Cursor);
    }

    [TestMethod]
    public void Paint_NoInput_DrawsNothingAndPlacesNoCursor()
    {
        SectionPainting painting = new(30, 8, "--no-input", "--ghost=g") { Input = new FzfInputView("query", 5) { HorizontalOffset = 3 }, Info = new FzfInfoView(1, 2) };

        (ScreenFrame frame, FzfPaintedInput input) = painting.Paint();

        Assert.AreEqual(new ScreenFrame(frame.Size), frame);
        Assert.AreEqual(new FzfPaintedInput(null, 3, 0), input);
    }

    [TestMethod]
    [DataRow(0, 4)]
    [DataRow(4, 0)]
    public void Paint_ScreenWithoutRoom_DrawsNothing(int columns, int rows)
    {
        (_, FzfPaintedInput input) = new SectionPainting(columns, rows).Paint();

        Assert.IsNull(input.Cursor);
    }

    [TestMethod]
    [DataRow("", "> type here", 9)]
    [DataRow("q", "> q", 2)]
    public void Paint_Ghost_ShowsWhileTheQueryIsEmpty(string query, string expectedRow, int widthPastPrompt)
    {
        SectionPainting painting = new(30, 8, "--ghost=type here") { Input = new FzfInputView(query, query.Length) };

        (ScreenFrame frame, FzfPaintedInput input) = painting.Paint();

        Assert.AreEqual(expectedRow, frame.RowText(Bottom).TrimEnd());
        Assert.AreEqual(2 + widthPastPrompt, input.EndColumn);
        Assert.AreEqual(query.Length == 0 ? FzfStylesMeasured.Dark256.Ghost : FzfStylesMeasured.Dark256.Query, frame[Bottom, 2].Style);
    }

    [TestMethod]
    public void Paint_GhostWiderThanTheRow_IsCut()
    {
        string[] rows = new SectionPainting(30, 8, "--ghost=a very long ghost text that does not fit").PaintRows();

        Assert.AreEqual("> a very long ghost text that", rows[Bottom]);
    }

    [TestMethod]
    public void Paint_DisabledSearch_DrawsTheQueryInTheDisabledStyle()
    {
        SectionPainting painting = new(30, 8, "--disabled", "--color=disabled:5") { Input = new FzfInputView("x", 1) { IsSearchDisabled = true } };

        ScreenFrame frame = painting.Paint().Frame;

        Assert.AreEqual(TerminalColour.FromAnsi(5), frame[Bottom, 2].Style.Foreground);
    }

    [TestMethod]
    public void Paint_BlockedInput_DimsTheQuery()
    {
        SectionPainting painting = new(30, 8) { Input = new FzfInputView("x", 1) { IsBlocked = true } };

        ScreenFrame frame = painting.Paint().Frame;

        Assert.AreEqual(CellAttributes.Bold | CellAttributes.Dim, frame[Bottom, 2].Style.Attributes);
    }

    [TestMethod]
    // The trailing space is not underlined.
    [DataRow("> ", "U.")]
    // fzf counts the three bytes of ❯ as three characters, so the space keeps the underline.
    [DataRow("❯ ", "UU")]
    // Everything after the last colour is drawn without attributes.
    [DataRow("\u001b[31mred\u001b[0m p> ", "UUU....")]
    [DataRow("\u001b[31mred", "UUU")]
    public void Paint_Prompt_UnderlinesAllButItsPlainEnd(string prompt, string expected)
    {
        ScreenFrame frame = new SectionPainting(30, 8, "--prompt=" + prompt, "--color=prompt:underline").Paint().Frame;

        string underlines = string.Concat(Enumerable.Range(0, expected.Length).Select(column => frame[Bottom, column].Style.Attributes.HasFlag(CellAttributes.Underline) ? 'U' : '.'));
        Assert.AreEqual(expected, underlines);
    }

    [TestMethod]
    public void Paint_PromptWiderThanTheRow_IsCutAndKeepsTheCursorOnTheRow()
    {
        SectionPainting painting = new(30, 8, "--prompt=a very long prompt that does not fit at all> ") { Input = new FzfInputView("xy", 2) };

        (ScreenFrame frame, FzfPaintedInput input) = painting.Paint();

        Assert.AreEqual("a very long prompt that do··y", frame.RowText(Bottom).TrimEnd());
        Assert.AreEqual(new FrameCursor(Bottom, 29), input.Cursor);
    }

    [TestMethod]
    public void Paint_RowTooNarrowForThePrompt_DrawsOnlyTheQuery()
    {
        ScreenFrame frame = new SectionPainting(2, 8) { Input = new FzfInputView("x", 1) }.Paint().Frame;

        Assert.AreEqual("x ", frame.RowText(Bottom));
    }
}
