using System.Buffers.Binary;
using System.Text;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sqlite.Reading;
using Snip.Csvkit.Sqlite.UnitTests.Reading;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>
/// Walks a written file's index b-tree (fileformat2.html 1.6), an index's or a WITHOUT ROWID table's, and checks its shape: leaves
/// all at one depth and none empty under a parent, and two keys or more on every interior page but the root.
/// </summary>
internal sealed class IndexTreeWalker(byte[] file, int pageSize, int usableSize)
{
    private readonly HashSet<int> leafDepths = [];

    /// <summary>The number of pages of the tree, overflow pages not counted.</summary>
    internal int PageCount { get; private set; }

    /// <summary>The tree's depth: 1 for a root that is a leaf.</summary>
    internal int Depth => leafDepths.Single();

    /// <summary>The entries' records in key order.</summary>
    internal List<byte[]> Walk(int rootPage)
    {
        List<byte[]> records = [];
        Visit(rootPage, 1, records);
        Assert.HasCount(1, leafDepths);
        return records;
    }

    /// <summary>The records of the index or WITHOUT ROWID table of this name, each as its values, <c>typeof:value</c>, joined with <c>|</c>.</summary>
    internal static string[] EntriesOf(byte[] file, string index, int pageSize = 4096, Encoding? text = null)
    {
        Encoding encoding = text ?? Encoding.UTF8;
        SqliteDatabaseHeader header = SqliteDatabaseHeader.Read(new MemoryStream(file));
        SqliteTableRows rows = new(new SqlitePages(new MemoryStream(file), header), encoding);
        long root = rows.Read(1).Single(row => row.Values[1].Text == index).Values[3].Integer;
        return [.. new IndexTreeWalker(file, pageSize, header.UsableSize).Walk((int)root).Select(record => Show(SqliteRecord.Decode(record, encoding)))];
    }

    private static string Show(SqlValue[] values) => string.Join('|', values.Select(DatabaseFiles.Show));

    private void Visit(int number, int depth, List<byte[]> records)
    {
        PageCount++;
        ReadOnlySpan<byte> page = file.AsSpan((number - 1) * pageSize, usableSize);
        bool isLeaf = page[0] == 0x0A;
        Assert.IsTrue(isLeaf || page[0] == 0x02);
        int cells = BinaryPrimitives.ReadUInt16BigEndian(page[3..]);
        Assert.IsTrue(depth == 1 || cells >= (isLeaf ? 1 : 2), $"Page {number} has {cells} keys.");
        for (int cell = 0; cell < cells; cell++)
        {
            int offset = BinaryPrimitives.ReadUInt16BigEndian(page[((isLeaf ? 8 : 12) + (2 * cell))..]);
            if (!isLeaf)
            {
                Visit((int)BinaryPrimitives.ReadUInt32BigEndian(page[offset..]), depth + 1, records);
                offset += 4;
            }

            records.Add(ReadPayload(page, offset));
        }

        if (isLeaf)
        {
            leafDepths.Add(depth);
        }
        else
        {
            Visit((int)BinaryPrimitives.ReadUInt32BigEndian(page[8..]), depth + 1, records);
        }
    }

    // 1.6, for an index page: X = ((U-12)*64/255)-23, M = ((U-12)*32/255)-23, K = M+((P-M)%(U-4)).
    private byte[] ReadPayload(ReadOnlySpan<byte> page, int offset)
    {
        int length = (int)SqliteVarint.Read(page, ref offset);
        int largest = ((usableSize - 12) * 64 / 255) - 23;
        int smallest = ((usableSize - 12) * 32 / 255) - 23;
        int filling = smallest + ((length - smallest) % (usableSize - 4));
        int local = length <= largest ? length : filling <= largest ? filling : smallest;
        List<byte> payload = [.. page.Slice(offset, local)];
        int next = local == length ? 0 : (int)BinaryPrimitives.ReadUInt32BigEndian(page[(offset + local)..]);
        while (next != 0)
        {
            ReadOnlySpan<byte> overflow = file.AsSpan((next - 1) * pageSize, usableSize);
            payload.AddRange(overflow.Slice(4, Math.Min(usableSize - 4, length - payload.Count)));
            next = (int)BinaryPrimitives.ReadUInt32BigEndian(overflow);
        }

        Assert.HasCount(length, payload);
        return [.. payload];
    }
}
