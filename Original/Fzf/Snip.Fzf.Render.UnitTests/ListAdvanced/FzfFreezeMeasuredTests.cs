using Snip.Fzf.Render.List;
using static Snip.Fzf.Render.ListAdvanced.AdvancedListMeasured;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary><c>--freeze-left</c> and <c>--freeze-right</c> against fzf 0.76.0's screens.</summary>
[TestClass]
public sealed class FzfFreezeMeasuredTests
{
    private static readonly string[] Texts =
    [
        "key-one:alpha beta gamma delta epsilon zeta eta theta:end-one",
        "k2:middle zebra here is a rather long text to cut away:end-two",
        "short:zebra:end",
        "a-very-long-first-field-that-takes-up-everything:zebra:and-a-long-last-field-too",
    ];

    private static readonly string[] TabbedTexts =
    [
        "a\tb\tc:middle zebra here is a rather long text to cut away again:end\ttwo",
        "x:zebra",
        ":lead:zebra and then a very long trailing text to be cut off:z",
    ];

    [TestMethod]
    public void Paint_BothSidesFrozen_MatchesFzf() =>
        AssertMatches(FzfFreezeCaptures.BothSides, Fields(Matched(Texts[1..])), 0, ["--delimiter=:", "--freeze-left=1", "--freeze-right=1"]);

    [TestMethod]
    public void Paint_LeftFrozenKeepingTheRightEnd_MatchesFzf() =>
        AssertMatches(FzfFreezeCaptures.LeftKeepingRight, Fields(Unqueried(Texts)), 0, ["--delimiter=:", "--freeze-left=1", "--keep-right", "--layout=reverse"]);

    [TestMethod]
    public void Paint_RightFrozen_MatchesFzf() =>
        AssertMatches(FzfFreezeCaptures.RightOnly, Fields(Matched(Texts[1..])), 0, ["--delimiter=:", "--freeze-right=1", "--multi", "--layout=reverse"]);

    private static FzfAdvancedListItem[] Fields(FzfAdvancedListItem[] results) => [.. results.Select(WithColonFields)];

    [TestMethod]
    public void Paint_BothSidesFrozenWithTabs_MatchesFzf() =>
        AssertMatches(FzfFreezeCaptures.BothSidesWithTabs, Fields(Matched(TabbedTexts)), 0, ["--delimiter=:", "--freeze-left=1", "--freeze-right=1", "--layout=reverse"]);

    [TestMethod]
    public void Paint_FrozenSidesThatMeet_MatchesFzf() =>
        AssertMatches(FzfFreezeCaptures.SidesThatMeet, Fields(Matched(TabbedTexts)), 0, ["--delimiter=:", "--freeze-left=2", "--freeze-right=2", "--layout=reverse"]);

    [TestMethod]
    public void Paint_MoreFieldsFrozenThanThereAre_MatchesFzf() =>
        AssertMatches(FzfFreezeCaptures.EveryFieldOnTheRight, Fields(Matched(TabbedTexts)), 0, ["--delimiter=:", "--freeze-right=5", "--layout=reverse"]);

    [TestMethod]
    public void Paint_NoHorizontalScroll_FreezesNothingAsInFzf() =>
        AssertMatches(FzfFreezeCaptures.NoHorizontalScroll, Fields(Matched(TabbedTexts)), 0, ["--delimiter=:", "--freeze-left=1", "--no-hscroll", "--layout=reverse"]);

    [TestMethod]
    public void Paint_LeftFieldThatMovesTheTabStops_MatchesFzf() =>
        AssertMatches(FzfFreezeCaptures.TabMovedByTheLeftField, Fields(Unqueried("k:abcdef\tx")), 0, ["--delimiter=:", "--freeze-left=1", "--layout=reverse"], columns: 17);

    [TestMethod]
    public void Paint_WordFieldsFrozen_LeavesOutTheirBlanksAsInFzf()
    {
        FzfAdvancedListItem matched = Matched("first  second third fourth zebra fifth sixth seventh  eighth")[0] with { Fields = WordFields(0, 7, 14, 20, 27, 33, 39, 45, 54, 60) };
        FzfAdvancedListItem unmatched = Unqueried("one two")[0] with { Fields = WordFields(0, 4, 7), IsMatched = false };

        AssertMatches(FzfFreezeCaptures.WordFields, [matched, unmatched], 0, ["--freeze-left=1", "--freeze-right=1", "--raw", "--layout=reverse"]);
    }

    private static FzfItemField[] WordFields(params int[] bounds) =>
        [.. bounds.Zip(bounds[1..], (start, end) => new FzfItemField(new FzfRuneRange(start, end), 0))];
}
