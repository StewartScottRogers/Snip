using Snip.Fzf.Render.List;
using static Snip.Fzf.Render.ListAdvanced.AdvancedListMeasured;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary><c>--color=ELEMENT:strip</c>, which drops results' own <c>--ansi</c> colours, against fzf 0.76.0's screens.</summary>
[TestClass]
public sealed class FzfStripMeasuredTests
{
    private static readonly string[] Texts =
    [
        "\e[31mred \e[1;42mzebra\e[0m tail",
        "plain \e[1;33mzebra\e[0m \e[44mx\e[0m",
        "\e[35mmagenta\e[K\e[0m zebra",
        "\e[7mzebra\e[0m",
    ];

    [TestMethod]
    public void Paint_ListTextStripped_KeepsOnlyTheMatchsAttributes() =>
        AssertMatches(FzfStripCaptures.Strip, ColoredMatched(Texts), 0, ["--read0", "--color=fg:strip"]);

    [TestMethod]
    public void Paint_ListTextStripped_StillFillsErasedLines()
    {
        FzfAdvancedListItem[] results = Colored(
            "one \e[44mblue\e[K\nnext \e[0mplain\n\e[41mred\e[0K\e[0m\nend",
            "x \e[42mgreen\e[K\e[0m",
            "last \e[45mline\e[K\n");
        results[0] = Selected(results[0]);

        AssertMatches(FzfStripCaptures.StripMulti, results, 0, ["--read0", "--color=fg:strip", "--multi"]);
    }

    [TestMethod]
    public void Paint_CurrentTextStripped_StripsOnlyTheCurrentLine() =>
        AssertMatches(FzfStripCaptures.StripCurrent, WithSelected(1), 1, ["--read0", "--color=current-fg:strip", "--multi"]);

    [TestMethod]
    public void Paint_SelectedTextStripped_StripsOnlySelectedLines() =>
        AssertMatches(FzfStripCaptures.StripSelected, WithSelected(1), 2, ["--read0", "--color=selected-fg:strip", "--multi"]);

    [TestMethod]
    public void Paint_MatchStripped_KeepsTheTextsColours() =>
        AssertMatches(FzfStripCaptures.StripMatch, ColoredMatched(Texts), 0, ["--read0", "--color=hl:strip,hl+:strip"]);

    [TestMethod]
    public void Paint_BackgroundsStripped_ChangesNothing() =>
        AssertMatches(FzfStripCaptures.StripBackground, Colored(Texts), 0, ["--read0", "--color=bg:strip,bg+:strip,selected-bg:strip"]);

    [TestMethod]
    public void Paint_CurrentTextRegularOverStrippedText_KeepsTheCurrentLinesColours() =>
        AssertMatches(FzfStripCaptures.StripRegularCurrent, Colored(Texts), 0, ["--read0", "--color=fg:strip,current-fg:regular"]);

    [TestMethod]
    public void Paint_NthRegularOverStrippedText_KeepsTheFieldsColours() =>
        AssertMatches(
            FzfStripCaptures.StripNth,
            [.. Colored(Texts).Select(WithSecondWord)],
            0,
            ["--read0", "--color=fg:dim:strip,nth:regular", "--nth=2"],
            adjust: view => view with { NthCoversWholeLine = false });

    [TestMethod]
    public void Paint_NthStripped_StripsOnlyTheFields()
    {
        FzfAdvancedListItem[] results = [.. Colored(Texts).Select(WithSecondWord)];
        results[0] = Selected(results[0]);

        AssertMatches(
            FzfStripCaptures.StripNthOnly,
            results,
            0,
            ["--read0", "--color=nth:strip", "--nth=2", "--multi"],
            adjust: view => view with { NthCoversWholeLine = false });
    }

    [TestMethod]
    public void Paint_WholeLineNthRegular_KeepsTheColours() =>
        AssertMatches(FzfStripCaptures.StripWholeNth, WithSelected(0), 0, ["--read0", "--color=fg:strip,nth:regular", "--multi"]);

    [TestMethod]
    public void Paint_NomatchStripped_StripsOnlyUnmatchedLines() =>
        AssertMatches(FzfStripCaptures.StripNomatch, OnlyTheFirstMatched(), 0, ["--read0", "--color=nomatch:strip", "--raw"]);

    [TestMethod]
    public void Paint_NomatchRegularOverStrippedText_KeepsUnmatchedLinesColours() =>
        AssertMatches(FzfStripCaptures.StripNomatchFg, OnlyTheFirstMatched(), 0, ["--read0", "--color=fg:strip,nomatch:regular", "--raw"]);

    [TestMethod]
    public void Paint_AlternateBackgroundStripped_StripsEveryOtherLine() =>
        AssertMatches(FzfStripCaptures.StripAlt, WithSelected(0), 0, ["--read0", "--color=alt-bg:237:strip", "--multi"]);

    [TestMethod]
    public void Paint_StrippedWhileJumping_KeepsTheStripe() =>
        AssertMatches(
            FzfStripCaptures.StripJump,
            ColoredMatched(Texts),
            0,
            ["--color=fg:strip,hl:strip", "--highlight-line"],
            adjust: view => view with { IsJumping = true });

    [TestMethod]
    public void Paint_AlternateBackgroundStrippedWhileJumping_StripsTheStripedLines() =>
        AssertMatches(
            FzfStripCaptures.StripJumpAlternate,
            Colored(Texts),
            0,
            ["--color=alt-bg:237:strip"],
            adjust: view => view with { IsJumping = true });

    [TestMethod]
    public void Paint_StrippedWithoutColours_KeepsTheTextsAttributes() =>
        AssertMatches(FzfStripCaptures.StripNoColour, ColoredMatched(Texts), 0, ["--read0", "--no-color", "--color=fg:strip"]);

    private static FzfAdvancedListItem[] WithSelected(int index)
    {
        FzfAdvancedListItem[] results = Colored(Texts);
        results[index] = Selected(results[index]);
        return results;
    }

    private static FzfAdvancedListItem[] OnlyTheFirstMatched()
    {
        FzfAdvancedListItem[] results = [.. Colored(Texts).Select(item => item with { IsMatched = false })];
        results[0] = results[0] with { IsMatched = true, Item = results[0].Item with { MatchPositions = [10, 11, 12, 13] } };
        return results;
    }

    private static FzfAdvancedListItem WithSecondWord(FzfAdvancedListItem result)
    {
        string text = result.Item.Text;
        int start = text.IndexOf(' ', StringComparison.Ordinal) + 1;
        int end = text.IndexOf(' ', start) is int space and >= 0 ? space : text.Length;
        return start == 0 ? result : result with { Item = result.Item with { NthRanges = [new FzfRuneRange(start, end)] } };
    }
}
