using Snip.Fzf.Render.List;
using static Snip.Fzf.Render.ListAdvanced.AdvancedListMeasured;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>Results whose <c>--ansi</c> text fills its lines with <c>ESC[K</c> under a background, against fzf 0.76.0's screens.</summary>
[TestClass]
public sealed class FzfLineFillMeasuredTests
{
    private const string Wrapped =
        "\e[44malpha beta gamma delta epsilon zeta eta theta iota\e[K\e[0m\nshort\n\e[41m日本語の文字列が右端で折り返される長い行です\e[K\nx";

    private static readonly string[] Fills =
    [
        "one \e[44mblue\e[K\nnext \e[0mplain\n\e[41mred\e[0K\e[0m\nend",
        "x \e[42mgreen\e[K\e[0m",
        "last \e[45mline\e[K\n",
    ];

    private static readonly string[] Scrolled =
    [
        "\e[44malpha beta gamma delta epsilon zeta eta theta iota zebra lambda mu nu xi\e[K\nshort zebra\e[K\e[0m\nplain alpha beta gamma delta epsilon zeta eta theta iota kappa",
        "\e[42mzebra\e[K\n\e[Kend",
    ];

    [TestMethod]
    public void Paint_LinesErasedToTheirEnd_FillsThemAsFzf() =>
        AssertMatches(FzfLineFillCaptures.Fills, Colored(Fills), 0, ["--read0"]);

    [TestMethod]
    public void Paint_ErasedSelectedAndCurrentLinesUnderHighlightLine_FillWinsOverHighlight()
    {
        FzfAdvancedListItem[] results = Colored(Fills);
        results[0] = Selected(results[0]);

        AssertMatches(FzfLineFillCaptures.FillsReverseHighlight, results, 1, ["--read0", "--layout=reverse", "--highlight-line", "--multi"]);
    }

    [TestMethod]
    public void Paint_EveryKindOfErase_FillsOnlyForEraseToTheEnd() =>
        AssertMatches(
            FzfLineFillCaptures.EraseKinds,
            Colored("\e[K none\n\e[44ma\e[1Kb\n\e[42mc\e[2Kd\n\e[41me\e[10Kf\n\e[43mg\e[Kh\e[45mi\e[Kj\n\e[46mk\e[K\e[0ml\e[Km\n\e[44mn\e[K\e[0mo\n\e[Kp"),
            0,
            ["--read0"]);

    [TestMethod]
    public void Paint_WrappedErasedLine_FillsItsLastPiece() =>
        AssertMatches(FzfLineFillCaptures.Wrap, Colored(Wrapped), 0, ["--read0", "--wrap"]);

    [TestMethod]
    public void Paint_ErasedLineWrappedAtWords_FillsItsLastPiece() =>
        AssertMatches(FzfLineFillCaptures.WrapWord, Colored(Wrapped), 0, ["--read0", "--wrap=word", "--layout=reverse", "--highlight-line"]);

    [TestMethod]
    public void Paint_WrappedErasedResultCutAtTheTop_FillsAsFzf() =>
        AssertMatches(FzfLineFillCaptures.WrapTopCut, Colored("first", Wrapped), 0, ["--read0", "--wrap"]);

    [TestMethod]
    public void Paint_ErasedLinesScrolledToTheMatch_FillsAsFzf() =>
        AssertMatches(FzfLineFillCaptures.Scroll, ColoredMatched(Scrolled), 0, ["--read0"]);

    [TestMethod]
    public void Paint_ErasedLinesUnderKeepRight_FillsAsFzf() =>
        AssertMatches(FzfLineFillCaptures.KeepRight, Colored(Scrolled), 0, ["--read0", "--keep-right", "--ellipsis=日"]);

    [TestMethod]
    public void Paint_ErasedLinesWithoutScrolling_FillsAsFzf() =>
        AssertMatches(FzfLineFillCaptures.NoScroll, ColoredMatched(Scrolled), 0, ["--read0", "--no-hscroll"]);

    [TestMethod]
    public void Paint_ErasedLinesWithFrozenFields_FillsAsFzf()
    {
        FzfAdvancedListItem[] results = ColoredMatched(
            "\e[44mk1:alpha beta gamma delta epsilon zeta eta theta zebra lambda:v1\e[K\nk2:\e[41mtwo\e[K\nend\e[0m",
            "\e[42mab:cd\e[K\nzebra");

        AssertMatches(FzfLineFillCaptures.Freeze, [.. results.Select(WithColonFields)], 0, ["--read0", "--freeze-left=1", "--freeze-right=1", "--delimiter=:"]);
    }

    [TestMethod]
    public void Paint_ErasedLinesWithGaps_LeavesTheGapUnfilled() =>
        AssertMatches(
            FzfLineFillCaptures.Gap,
            Colored("\e[44mone\e[K\ntwo\e[K\e[0m", "\e[41mthree\e[K\e[0m\n", "four"),
            0,
            ["--read0", "--gap=2", "--gap-line=-+"]);

    [TestMethod]
    public void Paint_LineFeedsShownInOneLine_AreUncolouredAndOnlyTheEndFills() =>
        AssertMatches(FzfLineFillCaptures.NoMultiLine, Colored(Fills), 0, ["--read0", "--no-multi-line"]);

    [TestMethod]
    public void Paint_ErasedWideCharactersAtTheRightEdge_FillsTheColumnLeft() =>
        AssertMatches(
            FzfLineFillCaptures.Wide,
            Colored("\e[44m日本語日本\e[K\nab日本語日\e[K\nabcdefghi\e[K\nabcdefgh\e[K\nx日本語日本語\e[K\nz"),
            0,
            ["--read0"],
            columns: 11);

    [TestMethod]
    public void Paint_ErasedLinesInRawMode_FillsAsFzf()
    {
        FzfAdvancedListItem[] results =
        [
            Colored("\e[44m\e[K\e[0mfoo\nbar\e[41m\e[K\e[0m\nx")[0] with { IsMatched = false },
            ColoredMatched("\e[44m\e[K\e[0mzebra foo\nx")[0],
        ];

        AssertMatches(FzfLineFillCaptures.Raw, results, 0, ["--read0", "--raw", "--color=nomatch:1"]);
    }

    [TestMethod]
    public void Paint_ErasedLinesWithoutColours_StillFillsInColour() =>
        AssertMatches(FzfLineFillCaptures.NoColour, Colored(Fills), 0, ["--read0", "--no-color"]);

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Paint_ErasedLinesWhileJumping_FillWinsOverTheStripe(bool hidesPointer) =>
        AssertMatches(
            hidesPointer ? FzfLineFillCaptures.JumpNoPointer : FzfLineFillCaptures.Jump,
            Colored(Fills),
            0,
            hidesPointer ? ["--read0", "--pointer="] : ["--read0", "--highlight-line"],
            adjust: view => view with { IsJumping = true });

    [TestMethod]
    public void Paint_ErasedLinesInAListOfFourColumns_StaysInTheList() =>
        AssertMatches(FzfLineFillCaptures.Narrow, Colored("\e[44mone\e[K\ntwo\e[K\nx"), 0, ["--read0"], columns: 4);

    [TestMethod]
    public void Paint_CodeRepeatedAtTheEnd_DropsTheLastColourAsFzf() =>
        AssertMatches(FzfLineFillCaptures.Repeated, Colored("\e[31mred\e[31m", "a \e[42mb\e[Kc\e[K", "x\ny\e[44m\e[K\n"), 0, ["--read0"]);

    [TestMethod]
    public void Paint_BrokenOffSequences_ShowsTheTextFzfShows() =>
        AssertMatches(
            FzfLineFillCaptures.Truncated,
            Colored("a\e[31", "b\e]8;;é\ac", "d\e", "g\e[", "h\ri"),
            0,
            ["--read0"]);

    [TestMethod]
    public void Paint_ErasedSingleLineResults_FillsAsFzf()
    {
        FzfAdvancedListItem[] results = Colored(
            "\e[44mblue\e[K\e[0m",
            "x \e[42mgreen\e[K\e[0m tail",
            "plain \e[41mred\e[0m\e[K",
            "ab \e[48;2;1;2;3mrgb\e[K\e[m");
        results[0] = Selected(results[0]);

        AssertMatches(FzfLineFillCaptures.OneLine, results, 1, ["--multi", "--highlight-line"]);
    }

    [TestMethod]
    public void Paint_ErasedSingleLinesScrolledToTheMatch_FillsAsFzf() =>
        AssertMatches(
            FzfLineFillCaptures.OneLineScroll,
            ColoredMatched("\e[44malpha beta gamma delta epsilon zeta eta theta iota zebra lambda mu nu xi\e[K\e[0m", "\e[42mshort zebra\e[K\e[0m"),
            0,
            ["--read0"]);
}
