using System.Text;
using Snip.Fzf.Render.List;

namespace Snip.Fzf.Render.ListAdvanced;

[TestClass]
public sealed class FzfFreezeSplitTests
{
    private static readonly Rune[] Text = [.. "  :ab :cd".EnumerateRunes()];
    private static readonly FzfItemField[] Fields = [new(new FzfRuneRange(0, 2), 0), new(new FzfRuneRange(2, 6), 1), new(new FzfRuneRange(6, 9), 0)];

    [TestMethod]
    [DataRow(0, 0, -1, -1)]
    [DataRow(1, 0, 0, -1)]
    [DataRow(2, 0, 5, -1)]
    [DataRow(9, 0, 9, -1)]
    [DataRow(0, 1, -1, 5)]
    [DataRow(0, 3, -1, 0)]
    [DataRow(2, 2, 5, 5)]
    public void Of_FrozenFields_CutsAtTheirText(int left, int right, int leftEnd, int rightStart)
    {
        FzfAdvancedListSettings settings = FzfAdvancedListSettings.Default with { FreezeLeft = left, FreezeRight = right };

        Assert.AreEqual(new FzfFreezeSplit(leftEnd, rightStart), FzfFreezeSplit.Of(Text, Fields, settings));
    }

    [TestMethod]
    public void Of_NoFields_FreezesNothingOnTheLeft() =>
        Assert.AreEqual(FzfFreezeSplit.None, FzfFreezeSplit.Of([], [], FzfAdvancedListSettings.Default with { FreezeLeft = 1, FreezeRight = 1 }));

    [TestMethod]
    public void Of_WrappedLines_FreezesNothing() =>
        Assert.AreEqual(FzfFreezeSplit.None, FzfFreezeSplit.Of(Text, Fields, FzfAdvancedListSettings.Default with { FreezeLeft = 1, Wrap = true }));

    [TestMethod]
    [DataRow(0, 5, 3, 5, 3, -1)]
    [DataRow(0, 9, 3, 5, 3, 5)]
    [DataRow(4, 9, 3, 5, 0, 1)]
    [DataRow(6, 9, 3, 5, 0, -1)]
    public void Within_Line_CountsFromItsStart(int start, int end, int leftEnd, int rightStart, int expectedLeft, int expectedRight) =>
        Assert.AreEqual(new FzfFreezeSplit(expectedLeft, expectedRight), new FzfFreezeSplit(leftEnd, rightStart).Within(new FzfRuneRange(start, end)));
}
