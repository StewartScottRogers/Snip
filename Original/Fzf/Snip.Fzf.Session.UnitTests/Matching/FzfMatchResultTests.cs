using System.Text;
using Snip.Fzf.Filter;
using Snip.Fzf.Session.Items;

namespace Snip.Fzf.Session.Matching;

[TestClass]
public sealed class FzfMatchResultTests
{
    private static readonly FzfMatchedItem Early = Entry(1, "early");
    private static readonly FzfMatchedItem Late = Entry(5, "late");

    [TestMethod]
    [DataRow(true, "late")]
    [DataRow(false, "early")]
    public void First_RankedOrNot_IsTheBestOrTheEarliestRead(bool isSorted, string expected)
    {
        FzfMatchResult result = new([Late, Early], "q", 2, isSorted, true, default, 0);

        Assert.AreEqual(expected, result.First!.Item.MatchText);
    }

    [TestMethod]
    public void FindIndex_ItemIndex_GivesItsPositionOrMinusOne()
    {
        FzfMatchResult result = new([Late, Early], "q", 2, true, true, default, 0);

        Assert.AreEqual(1, result.FindIndex(1));
        Assert.AreEqual(0, result.FindIndex(5));
        Assert.AreEqual(-1, result.FindIndex(3));
    }

    [TestMethod]
    public void Empty_BeforeAnySearch_HasNothing()
    {
        FzfMatchResult empty = FzfMatchResult.Empty;

        Assert.AreEqual(0, empty.Count);
        Assert.AreEqual(0, empty.TotalCount);
        Assert.IsNull(empty.First);
        Assert.IsFalse(empty.IsFinal);
    }

    [TestMethod]
    public void Unranked_Item_HasNoPointsNoMatchAndNoPositions()
    {
        Assert.IsEmpty(Early.Rank.Points);
        Assert.IsNull(Early.Match);
        Assert.IsEmpty(Early.Positions);
        Assert.AreEqual(1, Early.Index);
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfMatchedItem.Unranked(null!));
    }

    private static FzfMatchedItem Entry(int index, string line) =>
        FzfMatchedItem.Unranked(FzfSessionItem.Create(index, Encoding.UTF8.GetBytes(line), new FzfFilterSettings()));
}
