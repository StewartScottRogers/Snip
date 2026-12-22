using System.Buffers.Binary;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>The shape of written b-trees (fileformat2.html 1.6) at every number of entries, where a page is just filled.</summary>
[TestClass]
public sealed class SqliteTreeWriterTests
{
    private const int PageSize = 512;

    /// <summary>Records of 90 bytes stay whole on a page of 480 usable bytes, 5 to a leaf and 4 keys to an interior page.</summary>
    [TestMethod]
    public void WriteIndex_AnyNumberOfEntries_KeepsEachOnceInAWellFormedTree()
    {
        int deepest = 0;
        for (int count = 0; count <= 700; count++)
        {
            byte[][] records = [.. Enumerable.Range(0, count).Select(Record)];
            MemoryStream file = new();

            uint root = new SqliteTreeWriter(new SqlitePageWriter(file, PageSize, 480)).WriteIndex(records);

            IndexTreeWalker walker = new(file.ToArray(), PageSize, 480);
            CollectionAssert.AreEqual(records.Select(Convert.ToHexString).ToArray(), walker.Walk((int)root).Select(Convert.ToHexString).ToArray());
            Assert.AreEqual((file.Length / PageSize) - 1, walker.PageCount, "Every page is in the tree.");
            deepest = Math.Max(deepest, walker.Depth);
        }

        Assert.IsGreaterThanOrEqualTo(4, deepest);
    }

    /// <summary>1.6: an interior cell's key is the largest rowid to its left.</summary>
    [TestMethod]
    public void WriteTable_TwoLeaves_PartsThemByTheFirstsLargestRowId()
    {
        MemoryStream file = new();

        uint root = new SqliteTreeWriter(new SqlitePageWriter(file, PageSize, PageSize)).WriteTable([(5, new byte[300]), (300, new byte[300])]);

        byte[] page = file.ToArray().AsSpan(((int)root - 1) * PageSize, PageSize).ToArray();
        Assert.AreEqual(4u, root);
        Assert.AreEqual("05" + "0000" + "0001" + "01FB" + "00" + "00000003" + "01FB", Convert.ToHexString(page.AsSpan(0, 14)));
        Assert.AreEqual("00000002" + "05", Convert.ToHexString(page.AsSpan(0x1FB)));
    }

    private static byte[] Record(int number)
    {
        byte[] record = new byte[90];
        BinaryPrimitives.WriteInt32BigEndian(record, number);
        return record;
    }
}
