using Snip.Gdu.Scanner;

namespace Snip.Gdu.Storage;

[TestClass]
public sealed class StoredTreeTests
{
    /// <summary>A crafted database can hold any sizes; what the entries leave of a directory's own usage wraps around as gdu's int64 does.</summary>
    [TestMethod]
    [DataRow(9_000_000_000_000_000_000, 0, 446_744_073_709_551_616)]
    [DataRow(long.MinValue, long.MinValue, 0)]
    [DataRow(-5, 10, 20)]
    public void Build_ExtremeSizes_KeepsTheStoredTotals(long file, long directory, long ownUsage)
    {
        StoredItem[] rows =
        [
            new(1, null, "r", true, directory, directory, 0, long.MaxValue, 0, ' '),
            new(2, 1, "a", false, file, file, 0, 1, 0, ' '),
            new(3, 1, "b", false, file, file, 0, long.MinValue, 0, ' '),
        ];

        DiskDirectory root = new StoredTree(rows, '/').Build("/r")!;

        Assert.AreEqual((directory, long.MaxValue, ownUsage), (root.DiskUsage, root.ItemCount, root.OwnDiskUsage));
        Assert.AreEqual((file, long.MinValue), (root.Children[1].DiskUsage, root.Children[1].ItemCount));
    }
}
