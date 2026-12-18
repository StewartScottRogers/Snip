namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class GoStableSortTests
{
    [TestMethod]
    public void Sort_FewerThanABlock_InsertionSorts()
    {
        string[] items = ["c", "a", "b"];

        GoStableSort.Sort(items, (first, second) => string.CompareOrdinal(first, second) < 0);

        CollectionAssert.AreEqual(new[] { "a", "b", "c" }, items);
    }

    [TestMethod]
    public void Sort_ManyBlocks_SortsStably()
    {
        string[] items = [.. Enumerable.Range(0, 157).Select(index => ((index * 37) % 101).ToString("D3", System.Globalization.CultureInfo.InvariantCulture) + "-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture))];
        string[] expected = [.. items.OrderBy(item => item[..3], StringComparer.Ordinal)];

        GoStableSort.Sort(items, (first, second) => string.CompareOrdinal(first[..3], second[..3]) < 0);

        CollectionAssert.AreEqual(expected, items);
    }

    [TestMethod]
    public void Sort_Empty_DoesNothing()
    {
        string[] items = [];

        GoStableSort.Sort(items, (first, second) => string.CompareOrdinal(first, second) < 0);

        Assert.IsEmpty(items);
    }
}
