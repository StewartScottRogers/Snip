using System.Buffers.Binary;
using System.Text;

namespace Snip.Gdu.Storage.Sqlite;

[TestClass]
public sealed class SqliteTreeWriterTests
{
    /// <summary>Every entry is found once and in order, each interior page has two keys or more, and no leaf is empty.</summary>
    [TestMethod]
    [DataRow(0, 10)]
    [DataRow(1, 10)]
    [DataRow(3, 1500)]
    [DataRow(4, 1500)]
    [DataRow(5, 1500)]
    [DataRow(6, 1500)]
    [DataRow(9, 1500)]
    [DataRow(24, 1500)]
    [DataRow(25, 1500)]
    [DataRow(26, 1500)]
    [DataRow(200, 1500)]
    [DataRow(20000, 30)]
    public void WriteIndex_Entries_AreInOrderInASoundTree(int count, int nameLength)
    {
        string[] names = [.. Enumerable.Range(0, count).Select(index => index.ToString("D6", null).PadRight(nameLength, 'x'))];
        using MemoryStream stream = new();
        SqliteTreeWriter trees = new(new SqlitePageWriter(stream));

        uint root = trees.WriteIndex(names.Select(name => SqliteRecord.Encode(name)));

        List<string> found = [];
        ReadIndex(stream.ToArray(), root, isRoot: true, found);
        CollectionAssert.AreEqual(names.Select(name => name[..6]).ToArray(), found);
    }

    private static void ReadIndex(byte[] file, uint number, bool isRoot, List<string> found)
    {
        ReadOnlySpan<byte> page = file.AsSpan((int)(number - 1) * SqlitePageWriter.PageSize, SqlitePageWriter.PageSize);
        bool isLeaf = page[0] == SqliteFormat.IndexLeaf;
        int cells = BinaryPrimitives.ReadUInt16BigEndian(page[3..]);
        Assert.IsTrue(isRoot || cells >= (isLeaf ? 1 : 2), $"page {number} has {cells} cells");
        for (int index = 0; index < cells; index++)
        {
            int offset = BinaryPrimitives.ReadUInt16BigEndian(page[((isLeaf ? 8 : 12) + (2 * index))..]);
            if (!isLeaf)
            {
                ReadIndex(file, BinaryPrimitives.ReadUInt32BigEndian(page[offset..]), isRoot: false, found);
                offset += 4;
            }

            SqliteVarint.Read(page, ref offset);
            int header = offset;
            offset += (int)SqliteVarint.Read(page, ref header);
            found.Add(Encoding.UTF8.GetString(page.Slice(offset, 6)));
        }

        if (!isLeaf)
        {
            ReadIndex(file, BinaryPrimitives.ReadUInt32BigEndian(page[8..]), isRoot: false, found);
        }
    }
}
