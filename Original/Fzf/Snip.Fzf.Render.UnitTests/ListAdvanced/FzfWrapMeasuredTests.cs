using Snip.Fzf.Render.List;
using static Snip.Fzf.Render.ListAdvanced.AdvancedListMeasured;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary><c>--wrap</c> and <c>--wrap-sign</c> against fzf 0.76.0's screens.</summary>
[TestClass]
public sealed class FzfWrapMeasuredTests
{
    private static readonly string[] LongLines =
    [
        "alpha beta gamma delta epsilon zeta eta theta iota kappa zebra lambda mu nu",
        "short zebra",
        "tab\tone\ttwo\tzebra\tthree\tfour\tfive\tsix\tseven",
        "日本語の文字列が右端で折り返される長い行です zebra と続く文字列",
    ];

    [TestMethod]
    public void Paint_WrappedAtCharactersWithTheFirstSelected_MatchesFzf()
    {
        FzfAdvancedListItem[] results = Matched(LongLines);
        results[0] = Selected(results[0]);

        AssertMatches(FzfWrapCaptures.CharacterWrap, results, 1, ["--wrap", "--multi"]);
    }

    [TestMethod]
    public void Paint_WrappedAtWordsWithASignAndHighlightLine_MatchesFzf() =>
        AssertMatches(FzfWrapCaptures.WordWrap, Matched(LongLines), 0, ["--wrap=word", "--wrap-sign=>> ", "--layout=reverse", "--highlight-line"]);

    [TestMethod]
    public void Paint_ShortSelectedLineWithNthColours_MatchesFzf()
    {
        FzfAdvancedListItem[] results = [.. Unqueried("one zebra", "two zebra", "three zebra", "four zebra").Select(WithSecondWord)];
        results[0] = Selected(results[0]);

        AssertMatches(
            FzfWrapCaptures.SelectedHighlightedNth,
            results,
            0,
            ["--wrap", "--highlight-line", "--multi", "--color=nth:underline", "--nth=2"],
            adjust: view => view with { NthCoversWholeLine = false });
    }

    [TestMethod]
    public void Paint_NarrowListWithWideCharacters_MatchesFzf() =>
        AssertMatches(FzfWrapCaptures.NarrowList, Matched(LongLines), 0, ["--wrap", "--pointer=ab", "--marker=cd", "--multi"], columns: 11);

    private static FzfAdvancedListItem WithSecondWord(FzfAdvancedListItem item)
    {
        string text = item.Item.Text;
        return item with { Item = item.Item with { NthRanges = [new FzfRuneRange(text.IndexOf(' ', StringComparison.Ordinal) + 1, text.Length)] } };
    }

    [TestMethod]
    public void Paint_WrapSignWiderThanTheText_IsCutAsInFzf() =>
        AssertMatches(FzfWrapCaptures.CutWrapSign, Unqueried("日本語 zebra 文字", "ab cd"), 0, ["--wrap", "--wrap-sign=abcd", "--layout=reverse"], columns: 6);
}
