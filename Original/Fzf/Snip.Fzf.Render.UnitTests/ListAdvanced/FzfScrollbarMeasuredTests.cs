using System.Globalization;
using static Snip.Fzf.Render.ListAdvanced.AdvancedListMeasured;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary><c>--scrollbar</c> and <c>--no-scrollbar</c> against fzf 0.76.0's screens.</summary>
[TestClass]
public sealed class FzfScrollbarMeasuredTests
{
    private static FzfAdvancedListItem[] Hundred => Unqueried([.. Enumerable.Range(1, 100).Select(number => number.ToString(CultureInfo.InvariantCulture))]);

    [TestMethod]
    public void Paint_ListAtItsStart_MatchesFzf() =>
        AssertMatches(FzfScrollbarCaptures.Top, Hundred, 0, ["--layout=reverse"]);

    [TestMethod]
    public void Paint_ListScrolledToTheMiddle_MatchesFzf() =>
        AssertMatches(FzfScrollbarCaptures.Middle, Hundred, 49, ["--layout=reverse"], scrollOffset: 45);

    [TestMethod]
    public void Paint_ListAtItsEndInTheDefaultLayout_MatchesFzf() =>
        AssertMatches(FzfScrollbarCaptures.Bottom, Hundred, 99, ["--scrollbar=X"], scrollOffset: 92);

    [TestMethod]
    public void Paint_NoScrollbar_MatchesFzf() =>
        AssertMatches(FzfScrollbarCaptures.None, Hundred, 0, ["--no-scrollbar"]);

    [TestMethod]
    public void Paint_MultiLineResultsAtTheEnd_MatchesFzf() =>
        AssertMatches(FzfScrollbarCaptures.MultiLine, Unqueried("one\ntwo zebra\nthree", "single zebra", "a\nb zebra\nc\nd\ne\nf\ng\nh"), 2, ["--read0"], scrollOffset: 2);
}
