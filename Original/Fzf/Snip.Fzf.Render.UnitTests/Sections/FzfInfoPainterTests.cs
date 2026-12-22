using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// The info line of <see cref="FzfInfoPainter"/>. Rows measured on 2026-12-21 on the screens of the pinned fzf 0.76.0
/// (linux_amd64), as <see cref="FzfSectionCaptures"/> says; those with a spinner while the input was still open, whichever
/// frame showed then.
/// </summary>
[TestClass]
public sealed class FzfInfoPainterTests
{
    private const string LongInfo = "a plain info text that is far too long to fit";

    [TestMethod]
    [DataRow("default", "  30/30 ─────────────────────", "> item")]
    [DataRow("right", "─────────────────────── 30/30", "> item")]
    [DataRow("inline", "", "> item  < 30/30 ─────────────")]
    [DataRow("inline-right", "─────────────────────────────", "> item                  30/30")]
    [DataRow("hidden", "─────────────────────────────", "> item")]
    [DataRow("inline:[P]", "", "> item [P]30/30 ─────────────")]
    [DataRow("inline-right:[P]", "─────────────────────────────", "> item               [P]30/30")]
    public void Paint_EachStyle_PlacesTheCounter(string style, string infoRow, string inputRow)
    {
        string[] rows = Painting(30, new FzfInfoView(30, 30), "--info=" + style).PaintRows();

        Assert.AreEqual(infoRow, rows[4]);
        Assert.AreEqual(inputRow, rows[5]);
    }

    [TestMethod]
    [DataRow("default", "⠋ 30/30 ─────────────────────", "> item")]
    [DataRow("right", "───────────────────── ⠋ 30/30", "> item")]
    [DataRow("inline", "", "> item  < 30/30 ⠋ ───────────")]
    [DataRow("inline-right", "─────────────────────────────", "> item                ⠋ 30/30")]
    [DataRow("hidden", "─────────────────────────────", "> item")]
    public void Paint_EachStyleWhileReading_PlacesTheSpinner(string style, string infoRow, string inputRow)
    {
        string[] rows = Painting(30, new FzfInfoView(30, 30) { IsReading = true }, "--info=" + style).PaintRows();

        Assert.AreEqual(infoRow, rows[4]);
        Assert.AreEqual(inputRow, rows[5]);
    }

    [TestMethod]
    [DataRow(0, "⠋")]
    [DataRow(99, "⠋")]
    [DataRow(100, "⠙")]
    [DataRow(950, "⠏")]
    [DataRow(1000, "⠋")]
    public void Paint_SpinnerAtATime_ShowsTheFrameOfThatTenthOfASecond(int milliseconds, string expected)
    {
        ScreenFrame frame = Painting(30, new FzfInfoView(1, 1) { IsReading = true }, TimeSpan.FromMilliseconds(milliseconds)).Paint().Frame;

        Assert.AreEqual(expected, frame[4, 0].Grapheme);
        Assert.AreEqual(FzfStylesMeasured.Dark256.Spinner, frame[4, 0].Style);
    }

    [TestMethod]
    [DataRow("default", "30/30 ───────────────────────", "> item")]
    [DataRow("right", "─────────────────────── 30/30", "> item")]
    [DataRow("inline", "", "> item  < 30/30 ─────────────")]
    [DataRow("inline-right", "─────────────────────────────", "> item                  30/30")]
    public void Paint_NoSpinnerWhileReading_LeavesNoRoomForIt(string style, string infoRow, string inputRow)
    {
        string[] rows = Painting(30, new FzfInfoView(30, 30) { IsReading = true }, "--no-spinner", "--info=" + style).PaintRows();

        Assert.AreEqual(infoRow, rows[4]);
        Assert.AreEqual(inputRow, rows[5]);
    }

    [TestMethod]
    [DataRow("default", "  30/30", "> item")]
    [DataRow("right", "                        30/30", "> item")]
    [DataRow("inline", "", "> item  < 30/30")]
    [DataRow("inline-right", "", "> item                  30/30")]
    [DataRow("hidden", "", "> item")]
    public void Paint_NoSeparator_LeavesBlanks(string style, string infoRow, string inputRow)
    {
        string[] rows = Painting(30, new FzfInfoView(30, 30), "--no-separator", "--info=" + style).PaintRows();

        Assert.AreEqual(infoRow, rows[4]);
        Assert.AreEqual(inputRow, rows[5]);
    }

    [TestMethod]
    public void Paint_InlinePrefix_TakesThePromptStyleOrTheSpinnersWhileReading()
    {
        ScreenFrame idle = Painting(30, new FzfInfoView(1, 1), "--info=inline").Paint().Frame;
        ScreenFrame reading = Painting(30, new FzfInfoView(1, 1) { IsReading = true }, "--info=inline").Paint().Frame;

        Assert.AreEqual(FzfStylesMeasured.Dark256.Prompt, idle[5, 8].Style);
        Assert.AreEqual(FzfStylesMeasured.Dark256.Spinner, reading[5, 8].Style);
    }

    [TestMethod]
    [DataRow("default", "  a plain info text that is··", "> item")]
    [DataRow("right", "a plain info text that is ··", "> item")]
    public void Paint_CommandOutputWiderThanTheRow_IsCutBehindTheEllipsis(string style, string infoRow, string inputRow)
    {
        string[] rows = Painting(30, new FzfInfoView(1, 1) { CommandOutput = LongInfo }, "--info=" + style).PaintRows();

        Assert.AreEqual(infoRow, rows[4]);
        Assert.AreEqual(inputRow, rows[5]);
    }

    [TestMethod]
    public void Paint_ColouredCommandOutput_KeepsItsColoursAndIsCutBare()
    {
        FzfInfoView view = new(1, 1) { CommandOutput = "\u001b[32m" + LongInfo };

        ScreenFrame frame = Painting(30, view).Paint().Frame;

        Assert.AreEqual("  a plain info text that is f", frame.RowText(4).TrimEnd()[..29]);
        Assert.AreEqual(TerminalColour.FromAnsi(2), frame[4, 2].Style.Foreground);
    }

    [TestMethod]
    public void Paint_CommandOutputWithATab_ExpandsIt()
    {
        string[] rows = Painting(30, new FzfInfoView(1, 1) { CommandOutput = "a\tb" }, "--tabstop=4").PaintRows();

        Assert.AreEqual("  a   b ─────────────────────", rows[4]);
    }

    [TestMethod]
    public void Paint_CommandThatPrintedNothing_ShowsOnlyTheSeparator()
    {
        string[] rows = Painting(30, new FzfInfoView(9, 9) { CommandOutput = string.Empty }).PaintRows();

        Assert.AreEqual("   ──────────────────────────", rows[4]);
    }

    [TestMethod]
    // fzf counts the counter in bytes: each é counts twice, so the text is cut although it would fit.
    [DataRow(36, "exit 3 # ééééé", "  [Command failed: exit 3 # ééééé..")]
    [DataRow(29, "exit 3 and quite some more text", "  [Command failed: exit 3 ..")]
    public void Paint_LongFailedCommand_IsCutBehindDots(int columns, string command, string expected)
    {
        ScreenFrame frame = Painting(columns, new FzfInfoView(0, 0) { FailedCommand = command }).Paint().Frame;

        Assert.AreEqual(expected, frame.RowText(4).TrimEnd());
    }

    [TestMethod]
    [DataRow("--separator=<語>", "  30/30 <語><語><語><語><語><")]
    [DataRow("--separator=\u001b[31m=\u001b[32m-+", "  30/30 =-+=-+=-+=-+=-+=-+=-+")]
    [DataRow("--separator=abcdefghijklmnopqrstuvwxyz", "  30/30 abcdefghijklmnopqrstu")]
    public void Paint_SeparatorText_IsRepeatedAndCut(string option, string expected)
    {
        ScreenFrame frame = Painting(30, new FzfInfoView(30, 30), option).Paint().Frame;

        Assert.AreEqual(expected, frame.RowText(4).TrimEnd());
    }

    [TestMethod]
    public void Paint_SeparatorBesideABorderFacingTheInput_IsLeftOut()
    {
        string[] rows = new SectionPainting(30, 8, "--input-border", "--info=hidden").PaintRows();

        CollectionAssert.AreEqual(new[] { "╭────────────────────────────╮", "│ >                          │", "╰────────────────────────────╯" }, rows[5..]);
    }

    [TestMethod]
    [DataRow(6, "default", "  3..", "> tem")]
    [DataRow(6, "right", "30/30", "> tem")]
    [DataRow(13, "inline-right", "────────────", "> item   3..")]
    [DataRow(9, "inline-right", "────────", "> item")]
    [DataRow(7, "inline", "", "> item")]
    [DataRow(14, "inline", "", "> item  < 3..")]
    [DataRow(5, "default", "  ..", "> em")]
    public void Paint_NarrowScreen_CutsTheCounter(int columns, string style, string infoRow, string inputRow)
    {
        string[] rows = Painting(columns, new FzfInfoView(30, 30), "--info=" + style).PaintRows();

        Assert.AreEqual(infoRow, rows[4]);
        Assert.AreEqual(inputRow, rows[5]);
    }

    [TestMethod]
    [DataRow("default")]
    [DataRow("right")]
    [DataRow("hidden")]
    public void Paint_ScreenOfOneRow_KeepsTheInputOnly(string style)
    {
        SectionPainting painting = new(30, 1, "--info=" + style) { Info = new FzfInfoView(30, 30) };

        string[] rows = painting.PaintRows();

        CollectionAssert.AreEqual(new[] { ">" }, rows);
    }

    private static SectionPainting Painting(int columns, FzfInfoView info, params string[] arguments) =>
        new(columns, 6, arguments) { Input = new FzfInputView("item", 4), Info = info };

    private static SectionPainting Painting(int columns, FzfInfoView info, TimeSpan time) =>
        new(columns, 6) { Input = new FzfInputView("item", 4), Info = info, Time = time };
}
