using static Snip.Fzf.Render.ListAdvanced.AdvancedListMeasured;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>Multi-line results (<c>--read0</c>, <c>--no-multi-line</c>, <c>--marker-multi-line</c>) against fzf 0.76.0's screens.</summary>
[TestClass]
public sealed class FzfMultiLineMeasuredTests
{
    private static readonly string[] Texts = ["one\ntwo zebra\nthree", "single zebra", "a\nb zebra\nc\nd\ne\nf", "last\nzebra\n"];
    private static readonly string[] LongTexts = ["one\ntwo zebra\nthree", "single zebra", "a\nb zebra\nc\nd\ne\nf\ng\nh"];
    private static readonly string[] CarriageReturnTexts = ["one\r\ntwo zebra\r\nthree", "crlf zebra\r\n tail"];

    [TestMethod]
    public void Paint_AllSelected_MatchesFzf() =>
        AssertMatches(FzfMultiLineCaptures.AllSelected, [.. Matched(Texts).Select(Selected)], 1, ["--read0", "--multi"]);

    [TestMethod]
    public void Paint_LastResultCutAtTheBottom_MatchesFzf() =>
        AssertMatches(FzfMultiLineCaptures.CutAtBottom, [.. Matched(LongTexts).Select(Selected)], 0, ["--read0", "--multi", "--layout=reverse"]);

    [TestMethod]
    public void Paint_LastResultCutAtTheTopWhileWrapping_MatchesFzf() =>
        AssertMatches(FzfMultiLineCaptures.CutAtTopWhileWrapping, [.. Matched(LongTexts).Select(Selected)], 0, ["--read0", "--multi", "--wrap"]);

    [TestMethod]
    public void Paint_NoMultiLine_MatchesFzf() =>
        AssertMatches(FzfMultiLineCaptures.SingleLine, Matched(Texts), 0, ["--read0", "--no-multi-line"]);

    [TestMethod]
    public void Paint_WideMultiLineMarkers_MatchesFzf() =>
        AssertMatches(FzfMultiLineCaptures.WideMarkers, [.. Unqueried(Texts).Select(Selected)], 0, ["--read0", "--multi", "--marker-multi-line=ABCDEF"]);

    [TestMethod]
    public void Paint_CarriageReturns_MatchesFzf() =>
        AssertMatches(FzfMultiLineCaptures.CarriageReturns, [.. Matched(CarriageReturnTexts).Select(Selected)], 0, ["--read0", "--multi", "--layout=reverse"]);

    [TestMethod]
    public void Paint_NoMultiLineWrappedWithCarriageReturns_MatchesFzf() =>
        AssertMatches(FzfMultiLineCaptures.SingleWrappedLineWithCarriageReturns, Matched(CarriageReturnTexts), 0, ["--read0", "--no-multi-line", "--wrap", "--color=nth:underline"]);
}
