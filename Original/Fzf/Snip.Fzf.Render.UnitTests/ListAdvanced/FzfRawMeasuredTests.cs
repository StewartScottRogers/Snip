using Snip.Fzf.Render.List;
using static Snip.Fzf.Render.ListAdvanced.AdvancedListMeasured;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary><c>--raw</c> and <c>--gutter-raw</c> against fzf 0.76.0's screens.</summary>
[TestClass]
public sealed class FzfRawMeasuredTests
{
    private const string Red = "\u001b[31mred\u001b[0m other";
    private const string Green = "\u001b[32mgreen\u001b[0m zebra";

    [TestMethod]
    public void Paint_LinesThatDoNotMatch_AreDimmedAsInFzf() =>
        AssertMatches(
            FzfRawCaptures.Dimmed,
            [Match("zebra one"), Unmatched("no match"), Unmatched(Red), Match("two zebra"), Match(Green)],
            0,
            ["--raw", "--ansi", "--layout=reverse"]);

    [TestMethod]
    public void Paint_NomatchColourWithNthAndRawGutter_MatchesFzf() =>
        AssertMatches(
            FzfRawCaptures.ColouredNomatch,
            [.. new[] { Unmatched("zebra one"), Unmatched("no match"), Unmatched(Red), Match("two zebra"), Match(Green) }.Select(WithSecondWord)],
            0,
            ["--raw", "--ansi", "--color=nomatch:27:italic", "--gutter-raw=:", "--multi", "--nth=2", "--color=nth:underline"],
            adjust: view => view with { NthCoversWholeLine = false });

    private static FzfAdvancedListItem Unmatched(string text) => new(FzfListItem.FromAnsi(text)) { IsMatched = false };

    private static FzfAdvancedListItem Match(string text)
    {
        FzfListItem item = FzfListItem.FromAnsi(text);
        return new FzfAdvancedListItem(item with { MatchPositions = PositionsIn(item.Text) });
    }

    private static FzfAdvancedListItem WithSecondWord(FzfAdvancedListItem item)
    {
        string text = item.Item.Text;
        return item with { Item = item.Item with { NthRanges = [new FzfRuneRange(text.IndexOf(' ', StringComparison.Ordinal) + 1, text.Length)] } };
    }

    [TestMethod]
    public void Paint_WithoutUnicode_MatchesFzf() =>
        AssertMatches(
            FzfRawCaptures.Ascii,
            [Match("zebra one"), Unmatched("no match"), Unmatched(Red), Match("two zebra"), Match(Green)],
            0,
            ["--raw", "--ansi", "--no-unicode", "--layout=reverse"]);
}
