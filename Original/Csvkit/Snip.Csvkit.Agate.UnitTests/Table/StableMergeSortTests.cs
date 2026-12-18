using Snip.Csvkit.Agate.Table;
namespace Snip.Csvkit.Agate.UnitTests.Table;

/// <summary>The stable sort <c>sorted</c> stands for.</summary>
[TestClass]
public sealed class StableMergeSortTests
{
    [TestMethod]
    public void Sort_EqualKeys_KeepTheirOrder()
    {
        (int Key, string Name)[] items = [(2, "a"), (1, "b"), (2, "c"), (1, "d"), (0, "e")];

        (int Key, string Name)[] sorted = StableMergeSort.Sort(items, (left, right) => left.Key.CompareTo(right.Key));

        CollectionAssert.AreEqual(new[] { "e", "b", "d", "a", "c" }, sorted.Select(item => item.Name).ToArray());
    }

    [TestMethod]
    public void Sort_NoItems_ReturnsNone()
    {
        int[] sorted = StableMergeSort.Sort<int>([], (left, right) => left.CompareTo(right));

        Assert.IsEmpty(sorted);
    }

    [TestMethod]
    public void Sort_ComparisonThrows_LetsTheExceptionThrough()
    {
        Assert.ThrowsExactly<FormatException>(() => StableMergeSort.Sort([1, 2], (_, _) => throw new FormatException()));
    }
}
