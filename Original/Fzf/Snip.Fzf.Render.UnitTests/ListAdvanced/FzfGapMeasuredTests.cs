using Snip.Fzf.Render.List;
using static Snip.Fzf.Render.ListAdvanced.AdvancedListMeasured;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary><c>--gap</c> and <c>--gap-line</c> against fzf 0.76.0's screens.</summary>
[TestClass]
public sealed class FzfGapMeasuredTests
{
    private static readonly string[] Texts = ["one zebra", "two zebra", "three zebra", "four zebra"];

    [TestMethod]
    public void Paint_GapOfTwoLines_MatchesFzf() =>
        AssertMatches(FzfGapCaptures.TwoLines, Matched(Texts), 1, ["--read0", "--gap=2"], scrollOffset: 1);

    [TestMethod]
    public void Paint_ColouredGapLineWithATab_MatchesFzf() =>
        AssertMatches(FzfGapCaptures.ColouredLineWithTab, Unqueried(Texts), 0, ["--read0", "--gap", "--layout=reverse", "--gap-line=\u001b[31mr\u001b[0m-\tx"]);

    [TestMethod]
    public void Paint_MultiLineResultsWithoutUnicode_MatchesFzf() =>
        AssertMatches(
            FzfGapCaptures.AsciiMultiLine,
            [.. Unqueried("one\ntwo zebra\nthree", "single zebra", "a\nb zebra\nc\nd\ne\nf", "last\nzebra\n").Select(Selected)],
            0,
            ["--read0", "--gap", "--no-unicode", "--multi", "--wrap"]);

    [TestMethod]
    public void Paint_WideGapLine_MatchesFzf() =>
        AssertMatches(FzfGapCaptures.WideGapLine, Unqueried(Texts), 0, ["--read0", "--gap", "--gap-line=漢-", "--layout=reverse"]);

    [TestMethod]
    public void Paint_EmptyGapLineWithoutUnicode_MatchesFzf()
    {
        string[] texts = ["zebra one", "no match", "\u001b[31mred\u001b[0m other", "two zebra", "\u001b[32mgreen\u001b[0m zebra"];

        AssertMatches(
            FzfGapCaptures.AsciiWithoutGapLine,
            [.. texts.Select(text => new FzfAdvancedListItem(FzfListItem.FromAnsi(text)))],
            0,
            ["--ansi", "--no-unicode", "--gap-line=", "--gap", "--layout=reverse"]);
    }
}
