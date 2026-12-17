namespace Snip.Gdu.Analysis;

[TestClass]
public sealed class ListingOptionsTests
{
    [TestMethod]
    [DataRow(null, false, DiskSortKey.Size)]
    [DataRow("size", false, DiskSortKey.Size)]
    [DataRow("size", true, DiskSortKey.ApparentSize)]
    [DataRow("name", true, DiskSortKey.Name)]
    [DataRow("itemCount", false, DiskSortKey.ItemCount)]
    [DataRow("mtime", false, DiskSortKey.ModificationTime)]
    [DataRow("other", false, DiskSortKey.Size)]
    public void ListingSortKey_ConfiguredField_IsGdusSortSettingsKey(string? sortBy, bool apparent, DiskSortKey expected)
    {
        Assert.AreEqual(expected, new ListingOptions { SortBy = sortBy, ShowApparentSize = apparent }.ListingSortKey);
    }

    [TestMethod]
    [DataRow(null, false, DiskSortOrder.Descending)]
    [DataRow(null, true, DiskSortOrder.Ascending)]
    [DataRow("asc", false, DiskSortOrder.Ascending)]
    [DataRow("asc", true, DiskSortOrder.Descending)]
    [DataRow("desc", false, DiskSortOrder.Descending)]
    public void ListingSortOrder_ConfiguredOrderAndReverseSort_IsGdusSortSettingsOrder(string? sortOrder, bool reverse, DiskSortOrder expected)
    {
        Assert.AreEqual(expected, new ListingOptions { SortOrder = sortOrder, ReverseSort = reverse }.ListingSortOrder);
    }
}
