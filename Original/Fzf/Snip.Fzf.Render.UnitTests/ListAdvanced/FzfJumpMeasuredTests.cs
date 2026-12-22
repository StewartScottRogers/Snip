using System.Globalization;
using Snip.Fzf.Render.List;
using static Snip.Fzf.Render.ListAdvanced.AdvancedListMeasured;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary><c>--jump-labels</c> while fzf waits for one, against fzf 0.76.0's screens.</summary>
[TestClass]
public sealed class FzfJumpMeasuredTests
{
    private static readonly string[] Dozen = [.. Enumerable.Range(1, 12).Select(number => string.Create(CultureInfo.InvariantCulture, $"zebra {number}"))];

    [TestMethod]
    public void Paint_DefaultLabels_MatchesFzf() =>
        AssertMatches(FzfJumpCaptures.Labels, WithSelected(Matched(Dozen), 0), 1, ["--multi"], adjust: Jumping);

    [TestMethod]
    public void Paint_ThreeLabelsNoPointerAndAlternateBackground_MatchesFzf() =>
        AssertMatches(
            FzfJumpCaptures.AlternateBackgroundNoPointer,
            WithSelected(Unqueried(Dozen), 0),
            0,
            ["--pointer=", "--multi", "--layout=reverse", "--highlight-line", "--color=alt-bg:52", "--jump-labels=xyz"],
            adjust: Jumping);

    [TestMethod]
    public void Paint_HighlightedLines_MatchesFzf() =>
        AssertMatches(FzfJumpCaptures.HighlightedLines, WithSelected(Unqueried(Dozen), 1), 1, ["--multi", "--layout=reverse", "--highlight-line"], adjust: Jumping);

    private static FzfAdvancedListView Jumping(FzfAdvancedListView view) => view with { IsJumping = true };

    private static FzfAdvancedListItem[] WithSelected(FzfAdvancedListItem[] results, int selected)
    {
        results[selected] = Selected(results[selected]);
        return results;
    }

    [TestMethod]
    public void Paint_LabelsOnTheFirstTenRows_MatchesFzf() =>
        AssertMatches(FzfJumpCaptures.TenRows, Matched(Dozen), 0, [], adjust: Jumping, screenRows: 12);

    [TestMethod]
    public void Paint_RawResultsWithAlternateBackground_MatchesFzf() =>
        AssertMatches(
            FzfJumpCaptures.RawAlternateBackground,
            [
                .. Matched("zebra one"),
                .. new[] { "no match", "\u001b[31mred\u001b[0m other" }.Select(text => new FzfAdvancedListItem(FzfListItem.FromAnsi(text)) { IsMatched = false }),
                .. Matched("two zebra"),
                new FzfAdvancedListItem(FzfListItem.FromAnsi("\u001b[32mgreen\u001b[0m zebra") with { MatchPositions = PositionsIn("green zebra") }),
            ],
            0,
            ["--raw", "--ansi", "--layout=reverse", "--color=alt-bg:52"],
            adjust: Jumping);

    [TestMethod]
    public void Paint_CurrentLinePastTheLabels_MatchesFzf() =>
        AssertMatches(FzfJumpCaptures.CurrentLinePastTheLabels, Unqueried(Dozen), 4, ["--layout=reverse", "--jump-labels=xyz", "--highlight-line"], adjust: Jumping);
}
