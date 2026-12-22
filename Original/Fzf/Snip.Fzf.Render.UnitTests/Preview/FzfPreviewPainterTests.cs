using Snip.Fzf.Render.Borders;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Render.Theme.FzfStylesMeasured;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// <see cref="FzfPreviewPainter"/> through fzf's options. The rows expected were read from fzf 0.76.0's own screen, measured
/// as <see cref="FzfPreviewCaptures"/> says, unless a test says otherwise.
/// </summary>
[TestClass]
public sealed class FzfPreviewPainterTests
{
    private const string Top = "╭──────────────────╮";
    private const string Blank = "│                  │";
    private const string Bottom = "╰──────────────────╯";

    private static readonly string[] ShortLines = ["one\n", "two\n", "three\n"];
    private static readonly string[] WrapLines =
    [
        "\u001b[31mthe quick brown fox jumps over\u001b[0m the lazy dog and then some\n",
        "abcdefghijklmnopqrstuvwxyzabcdefghijklmnopqrstuvwxyz\n",
        "x\ty\tz\tw\tv\n", "1234567890123456\n", "12345678901234567\n", "end\n",
    ];

    [TestMethod]
    public void Paint_PlainTextThatFits_DrawsLinesWithoutPosition()
    {
        PreviewPainting painting = new(8);

        bool isScrollable = painting.Paint(ShortLines);

        AssertRows(painting, Top, "│ one              │", "│ two              │", "│ three            │", Blank, Blank, Blank, Bottom);
        Assert.IsFalse(isScrollable);
        Assert.AreEqual(CellStyle.Default, painting.StyleAt(0, 0));
    }

    [TestMethod]
    public void Paint_EmptyOutput_DrawsOnlyTheBorder()
    {
        PreviewPainting painting = new(8);

        Assert.IsFalse(painting.Paint());

        AssertRows(painting, Top, Blank, Blank, Blank, Blank, Blank, Blank, Bottom);
    }

    [TestMethod]
    public void Paint_LongLineWithoutWrap_CutsItAndShowsPositionAndScrollbar()
    {
        PreviewPainting painting = new(8);

        bool isScrollable = painting.Paint(FzfPreviewCaptures.LongLines);

        AssertRows(painting, Top, "│ plain one   1/12││", "│ the quick brown ││", "│ three           ││", "│ four             │", "│ five             │", "│ six              │", Bottom);
        Assert.IsTrue(isScrollable);
        Assert.AreEqual(new CellStyle(Ansi(144), Default, CellAttributes.Reverse), painting.StyleAt(0, 15));
        Assert.AreEqual(painting.Styles.PreviewScrollbar, painting.StyleAt(0, 16));
    }

    [TestMethod]
    public void Paint_WrapWord_SplitsAtSpacesAndWrapsLongWords()
    {
        PreviewPainting painting = new(14, "--preview-window=wrap-word");

        painting.Paint(WrapLines);

        AssertRows(
            painting,
            Top, "│ the quick bro1/6 │", "│ ↳ fox jumps over │", "│ ↳ the lazy dog   │", "│ ↳ and then some  │", "│ abcdefghijklmnop │", "│ ↳ qrstuvwxyzabcd │",
            "│ ↳ efghijklmnopqr │", "│ ↳ stuvwxyz       │", "│ x       y        │", "│ ↳ z     w        │", "│ ↳ v              │", "│ 1234567890123456 │", Bottom);
        Assert.AreEqual(Style(Default, CellAttributes.Dim), painting.StyleAt(1, 0));
        Assert.AreEqual(Style(Ansi(1)), painting.StyleAt(1, 2));
    }

    [TestMethod]
    public void Paint_WrapSign_IsDrawnDimmedInTheTextsColour()
    {
        PreviewPainting painting = new(14, "--preview-window=wrap", "--preview-wrap-sign=>>>>");

        painting.Paint(WrapLines);

        AssertRows(
            painting,
            Top, "│ the quick bro1/6 │", "│ >>>>fox jumps ov │", "│ >>>>er the lazy  │", "│ >>>>dog and then │", "│ >>>> some        │", "│ abcdefghijklmnop │",
            "│ >>>>qrstuvwxyzab │", "│ >>>>cdefghijklmn │", "│ >>>>opqrstuvwxyz │", "│ x       y        │", "│ >>>>z       w    │", "│ >>>>    v        │", Bottom);
        Assert.AreEqual(Style(Ansi(1), CellAttributes.Dim), painting.StyleAt(2, 0));
    }

    [TestMethod]
    [DataRow("--preview-window=6,wrap", "1/6", "123456", DisplayName = "a sign as wide as the preview")]
    [DataRow("--preview-window=6,wrap-word", "1/6", "123456", DisplayName = "the same between words")]
    [DataRow("--preview-window=4,wrap", "1/6", "1234", DisplayName = "a wider sign, cut")]
    public void Paint_WrapSignAsWideAsThePreview_FillsTheRows(string window, string position, string sign)
    {
        PreviewPainting painting = new(new TerminalSize(24, 8), window, "--preview-wrap-sign=123456");

        painting.Paint(WrapLines);

        string[] rows = painting.Rows();
        Assert.AreEqual($"│ {"the"[..(sign.Length - 3)]}{position} │", rows[1]);
        Assert.IsTrue(rows[2..7].All(row => row == $"│ {sign} │"), painting.Frame.ToString());
    }

    [TestMethod]
    [DataRow("+5", "five        5/12 ", "six              ", "seven           │")]
    [DataRow("+{2}", "three       3/12 ", "four            │", "five            │")]
    [DataRow("+9/2", "six         6/12 ", "seven            ", "eight           │")]
    [DataRow("~2", "plain one   3/12 ", "the quick brown  ", "three           │")]
    [DataRow("~9", "plain one  10/12 ", "the quick brown  ", "three            ")]
    [DataRow("~2147483647", "pla2147483648/12 ", "the quick brown  ", "three            ")]
    [DataRow("follow", "seven       7/12 ", "eight            ", "nine             ")]
    [DataRow("follow,wrap", "seven       7/12 ", "eight            ", "nine             ")]
    [DataRow("noinfo", "plain one       │", "the quick brown │", "three           │")]
    public void Paint_PreviewWindowOption_StartsAtItsLine(string window, string first, string second, string third)
    {
        PreviewPainting painting = new(8, "--preview-window=" + window);

        painting.Paint(FzfPreviewCaptures.LongLines);

        CollectionAssert.AreEqual(new[] { $"│ {first}│", $"│ {second}│", $"│ {third}│" }, painting.Rows()[1..4]);
    }

    [TestMethod]
    public void Paint_WrappedHeaderFillsThePreview_KeepsTheLastRowForTheBody()
    {
        PreviewPainting painting = new(new TerminalSize(24, 6), "--preview-window=~1,wrap");

        painting.Paint(WrapLines);

        AssertRows(painting, "╭──────────╮", "│ the q2/6 │", "│ ↳ k brow││", "│ ↳ n fox  │", "│ abcdefgh │", "╰──────────╯");
    }

    [TestMethod]
    public void Paint_LabelAtTheBottom_IsDrawnOnTheBorder()
    {
        PreviewPainting painting = new(8, "--preview-label=LBL", "--preview-label-pos=3:bottom");

        painting.Paint(ShortLines);

        Assert.AreEqual("╰─LBL──────────────╯", painting.Rows()[^1]);
        Assert.AreEqual(painting.Styles.PreviewLabel, painting.Frame[7, 22].Style);
    }

    [TestMethod]
    public void Paint_Label_IsCentredOnTheTop()
    {
        PreviewPainting painting = new(8, "--preview-label=LBL");

        painting.Paint(ShortLines);

        Assert.AreEqual("╭───────LBL────────╮", painting.Rows()[0]);
    }

    [TestMethod]
    public void Paint_NoRightBorder_PutsTheScrollbarInTheKeptColumn()
    {
        PreviewPainting painting = new(8, "--color=preview-bg:4", "--preview-window=border-left,~1");

        painting.Paint(FzfPreviewCaptures.LongLines);

        CollectionAssert.AreEqual(new[] { "│ plain one    2/12 ", "│ the quick brown f│" }, painting.Rows()[..2]);
        Assert.AreEqual(Style(Default, Ansi(4)), painting.StyleAt(0, 0));
        Assert.AreEqual(CellStyle.Default, painting.Frame[0, 39].Style);
        Assert.AreEqual(Style(Ansi(59), Ansi(4)), painting.Frame[1, 39].Style);
    }

    [TestMethod]
    public void Paint_NoScrollbar_UsesTheWholeWidth()
    {
        PreviewPainting painting = new(8, "--no-scrollbar", "--preview-window=border-left");

        painting.Paint(FzfPreviewCaptures.LongLines);

        CollectionAssert.AreEqual(new[] { "│ plain one     1/12", "│ the quick brown fo" }, painting.Rows()[..2]);
    }

    [TestMethod]
    public void Paint_ReversedDefaultPreviewColour_KeepsTheBackgroundAndDropsTheAttribute()
    {
        PreviewPainting painting = new(8, "--color=preview-fg:-1:reverse,preview-bg:4");

        painting.Paint(ShortLines);

        Assert.AreEqual(Style(Default, Ansi(4)), painting.StyleAt(0, 0));
    }

    [TestMethod]
    public void Paint_OutputUnchanged_TakesSeveralLinesForScrollable()
    {
        PreviewPainting painting = new(8);

        bool isScrollable = painting.Paint(new FzfPreviewView(ShortLines, 0) { IsUnchanged = true });

        Assert.IsTrue(isScrollable);
        Assert.AreEqual("│ one          1/3 │", painting.Rows()[1]);
    }

    [TestMethod]
    [DataRow("x\n", null, DisplayName = "one line")]
    [DataRow("0123456789abcdef\n", "x\n", DisplayName = "a first line that fills its row, then the last")]
    public void Paint_OutputUnchangedUpToItsLastLine_IsNotScrollable(string first, string? second)
    {
        PreviewPainting painting = new(8);
        string[] lines = second is null ? [first] : [first, second];

        Assert.IsFalse(painting.Paint(new FzfPreviewView(lines, 0) { IsUnchanged = true }));
    }

    [TestMethod]
    [DataRow("--preview-window=right", "plain one ⠇ 1/12", DisplayName = "beside the position")]
    [DataRow("--preview-window=noinfo", "plain one      ⠇", DisplayName = "alone without info")]
    [DataRow("--preview-window=2", "pl", DisplayName = "not at all when there is no room")]
    public void Paint_Spinner_IsDrawnAtTheTopRight(string window, string expected)
    {
        PreviewPainting painting = new(8, window);

        painting.Paint(new FzfPreviewView(FzfPreviewCaptures.LongLines, 0) { Spinner = "⠇" });

        Assert.AreEqual($"│ {expected}││", painting.Rows()[1]);
    }

    [TestMethod]
    [DataRow("--preview-window=right", "      Loading ..")]
    [DataRow("--preview-window=6", "Load..")]
    [DataRow("--preview-window=1", ".")]
    public void Paint_Loading_ShowsTheMessageCutToTheWidth(string window, string expected)
    {
        PreviewPainting painting = new(8, window);

        bool isScrollable = painting.Paint(new FzfPreviewView([], 0) { IsLoading = true });

        Assert.IsFalse(isScrollable);
        Assert.AreEqual($"│ {expected} │", painting.Rows()[1]);
    }

    [TestMethod]
    public void Paint_LoadingOverEarlierOutput_KeepsItsLinesAndScrollbar()
    {
        PreviewPainting painting = new(8);

        painting.Paint(new FzfPreviewView(FzfPreviewCaptures.LongLines, 0) { IsLoading = true });

        CollectionAssert.AreEqual(new[] { "│ plain Loading ..││", "│ the quick brown ││" }, painting.Rows()[1..3]);
    }

    [TestMethod]
    [DataRow("--preview-window=wrap", "ab日本語日本語日", "↳ 本語日        ")]
    [DataRow("--preview-window=right", "ab日本語日本語日", "                ")]
    public void Paint_WideCharacters_AreNeverSplit(string window, string first, string second)
    {
        PreviewPainting painting = new(8, window);

        painting.Paint("ab日本語日本語日本語日\n");

        CollectionAssert.AreEqual(new[] { $"│ {first} │", $"│ {second} │" }, painting.Rows()[1..3]);
    }

    [TestMethod]
    public void Paint_WordWrapWithNothingAfterTheSign_GoesOnBelowIt()
    {
        PreviewPainting painting = new(8, "--preview-window=4,wrap-word", "--preview-wrap-sign=1234");

        painting.Paint("abcd \n", "ef\n");

        CollectionAssert.AreEqual(new[] { "│ abcd │", "│ 1234 │", "│ ef   │" }, painting.Rows()[1..4]);
    }

    [TestMethod]
    public void Paint_WordWrapPastTheLastRow_FillsThePreview()
    {
        PreviewPainting painting = new(6, "--preview-window=8,wrap-word");

        Assert.IsTrue(painting.Paint("a bbbbbbbb ccccc ddddd eeeee fffff\n"));
        Assert.AreEqual("│ ↳ ccccc  │", painting.Rows()[4]);
    }

    [TestMethod]
    [DataRow("--preview-window=wrap", "↳ xy z          ")]
    [DataRow("--preview-window=right", "q               ")]
    public void Paint_ColourChangeAfterAFullRow_GoesOnBelowOrIsCut(string window, string second)
    {
        PreviewPainting painting = new(8, window);

        painting.Paint("0123456789abcdef\u001b[31mxy\u001b[0m z\n", "q\n");

        CollectionAssert.AreEqual(new[] { "│ 0123456789abcdef │", $"│ {second} │" }, painting.Rows()[1..3]);
    }

    [TestMethod]
    public void Paint_ScrolledOutputShorterThanThePreview_ShowsPosition()
    {
        PreviewPainting painting = new(8, "--preview-window=~1,+4");

        Assert.IsTrue(painting.Paint(FzfPreviewCaptures.AnsiLines));

        CollectionAssert.AreEqual(new[] { "│ red bold on g4/5 │", "│ fill             │" }, painting.Rows()[1..3]);
    }

    [TestMethod]
    public void Paint_ColourOffAndLineFill_KeepsAttributesOnly()
    {
        PreviewPainting painting = new(8, "--no-color");

        painting.Paint("\u001b[1;31;44mbold\u001b[K\n");

        Assert.AreEqual(Style(Default, CellAttributes.Bold), painting.StyleAt(0, 0));
        Assert.AreEqual(CellStyle.Default, painting.StyleAt(0, 4));
    }

    [TestMethod]
    public void Paint_LineOfGraphicsOnly_TakesNoRow()
    {
        PreviewPainting painting = new(8);

        painting.Paint("a\n", "\u001b_Gi=1;AAAA\u001b\\\n", "b\u001b_Gi=1;AAAA\u001b\\c\n");

        CollectionAssert.AreEqual(new[] { "│ a                │", "│ bc               │", Blank }, painting.Rows()[1..4]);
    }

    [TestMethod]
    [DataRow(0, 5)]
    [DataRow(5, 0)]
    public void Paint_NoRoomForText_DrawsNoText(int width, int height)
    {
        PreviewPainting painting = new(8);
        Layout.FzfSection section = painting.Section with { Content = new FzfRectangle(1, 22, width, height) };

        bool isScrollable = new FzfPreviewPainter(painting.Settings, painting.Styles)
            .Paint(painting.Frame, section, painting.Layout.ActivePreview, new FzfPreviewView(FzfPreviewCaptures.LongLines, 0));

        Assert.IsFalse(isScrollable);
        AssertRows(painting, Top, Blank, Blank, Blank, Blank, Blank, Blank, Bottom);
    }

    private static void AssertRows(PreviewPainting painting, params string[] expected) =>
        CollectionAssert.AreEqual(expected, painting.Rows(), painting.Frame.ToString());
}
