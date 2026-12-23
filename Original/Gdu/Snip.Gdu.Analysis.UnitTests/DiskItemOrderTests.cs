using Snip.Gdu.Scanner;

namespace Snip.Gdu.Analysis;

[TestClass]
public sealed class DiskItemOrderTests
{
    private static readonly DiskItemOrder Order = new('/');

    [TestMethod]
    public void Sort_ByItemCount_UsesTheDisplayedCountThenTheName()
    {
        DiskDirectory directory = Directory("/r/dir");
        DiskFile one = File("/r/one", 5, DateTimeOffset.UnixEpoch);
        DiskFile two = File("/r/two", 1, DateTimeOffset.UnixEpoch);

        IReadOnlyList<DiskItem> sorted = Order.Sort([two, directory, one], DiskSortKey.ItemCount, DiskSortOrder.Ascending);

        Assert.AreEqual("dir one two", string.Join(' ', sorted.Select(Order.BaseName)));
        Assert.AreEqual(0, DiskItemOrder.DisplayedItemCount(directory));
        Assert.AreEqual(1, DiskItemOrder.DisplayedItemCount(one));
    }

    [TestMethod]
    public void Sort_ByModificationTime_PutsTheOldestFirstThenTheName()
    {
        DiskFile newer = File("/r/a", 1, DateTimeOffset.UnixEpoch.AddDays(1));
        DiskFile older = File("/r/b", 1, DateTimeOffset.UnixEpoch);
        DiskFile tied = File("/r/c", 1, DateTimeOffset.UnixEpoch);

        IReadOnlyList<DiskItem> sorted = Order.Sort([newer, tied, older], DiskSortKey.ModificationTime, DiskSortOrder.Ascending);

        Assert.AreEqual("b c a", string.Join(' ', sorted.Select(Order.BaseName)));
    }

    [TestMethod]
    public void Sort_ByNameDescending_IgnoresSizes()
    {
        DiskFile small = File("/r/a2", 1, DateTimeOffset.UnixEpoch);
        DiskFile large = File("/r/a10", 9, DateTimeOffset.UnixEpoch);

        IReadOnlyList<DiskItem> sorted = Order.Sort([small, large], DiskSortKey.Name, DiskSortOrder.Descending);

        Assert.AreEqual("a10 a2", string.Join(' ', sorted.Select(Order.BaseName)));
    }

    [TestMethod]
    [DataRow('/', "/", "/")]
    [DataRow('/', "/r/name", "name")]
    [DataRow('/', "/r/name/", "name")]
    [DataRow('\\', "C:\\", "\\")]
    [DataRow('\\', "C:\\t\\a", "a")]
    public void BaseName_Path_IsGosFilepathBase(char separator, string fullPath, string expected)
    {
        Assert.AreEqual(expected, new DiskItemOrder(separator).BaseName(File(fullPath, 1, DateTimeOffset.UnixEpoch)));
    }

    [TestMethod]
    public void Sort_FileInAnArchiveOnWindows_IsNamedByWhatFollowsTheSlash()
    {
        DiskFile inArchive = new("z", new ScanEntry("z", "C:\\a.zip/z", ScanEntryKind.RegularFile, 1, 1, DateTimeOffset.UnixEpoch));
        DiskFile other = new("b", new ScanEntry("b", "C:\\a.zip\\b", ScanEntryKind.RegularFile, 1, 1, DateTimeOffset.UnixEpoch));
        DiskItemOrder order = new('\\');

        IReadOnlyList<DiskItem> sorted = order.Sort([inArchive, other], DiskSortKey.Name, DiskSortOrder.Ascending);

        Assert.AreEqual("b z", string.Join(' ', sorted.Select(order.BaseName)));
    }

    [TestMethod]
    public void Compare_KeyOutsideTheEnum_ComparesByNameOnly()
    {
        DiskFile large = File("/r/a", 9, DateTimeOffset.UnixEpoch);
        DiskFile small = File("/r/b", 1, DateTimeOffset.UnixEpoch);

        int result = Order.Compare(large, small, (DiskSortKey)99);

        Assert.IsLessThan(0, result);
    }

    [TestMethod]
    public void IsVirtualTop_FileWithEmptyPath_IsFalse()
    {
        Assert.IsFalse(DiskItemOrder.IsVirtualTop(File(string.Empty, 1, DateTimeOffset.UnixEpoch)));
    }

    [TestMethod]
    public void Members_NullArgument_Throw()
    {
        DiskFile file = File("/r/a", 1, DateTimeOffset.UnixEpoch);
        Assert.ThrowsExactly<ArgumentNullException>(() => DiskItemOrder.IsVirtualTop(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => DiskItemOrder.DisplayedItemCount(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => Order.BaseName(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => Order.Compare(null!, file, DiskSortKey.Size));
        Assert.ThrowsExactly<ArgumentNullException>(() => Order.Compare(file, null!, DiskSortKey.Size));
        Assert.ThrowsExactly<ArgumentNullException>(() => Order.Sort(null!, DiskSortKey.Size, DiskSortOrder.Ascending));
    }

    private static DiskFile File(string fullPath, long size, DateTimeOffset modified) =>
        new(fullPath, new ScanEntry(fullPath, fullPath, ScanEntryKind.RegularFile, size, size, modified));

    private static DiskDirectory Directory(string fullPath) =>
        new(fullPath, new ScanEntry(fullPath, fullPath, ScanEntryKind.Directory, 0, 0, DateTimeOffset.UnixEpoch));
}
