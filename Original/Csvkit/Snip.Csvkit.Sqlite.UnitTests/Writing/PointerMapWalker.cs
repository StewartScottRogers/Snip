using System.Buffers.Binary;
using System.Text;
using Snip.Csvkit.Sqlite.Reading;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>
/// Walks every b-tree and overflow chain of a written file, sharing no code with the writer, and works out the entry each
/// page must have in the pointer map (fileformat2.html 1.8).
/// </summary>
internal sealed class PointerMapWalker
{
    private readonly byte[] file;
    private readonly int pageSize;
    private readonly int usableSize;

    private PointerMapWalker(byte[] file)
    {
        this.file = file;
        int written = BinaryPrimitives.ReadUInt16BigEndian(file.AsSpan(16));
        pageSize = written == 1 ? 65536 : written;
        usableSize = pageSize - file[20];
    }

    /// <summary>Each page's kind and parent as its own entry must hold them, page 1 apart.</summary>
    private Dictionary<uint, (byte Kind, uint Parent)> Expected { get; } = [];

    /// <summary>
    /// Fails unless every page from 3 on is in a tree or a chain or is a pointer-map page, every entry is right, every root
    /// comes before every other page and the header names the largest.
    /// </summary>
    /// <returns>How many pointer-map pages the file has.</returns>
    internal static int Check(byte[] file)
    {
        PointerMapWalker walker = new(file);
        SqliteDatabaseHeader header = SqliteDatabaseHeader.Read(new MemoryStream(file));
        SqliteTableRows rows = new(new SqlitePages(new MemoryStream(file), header), Encoding.UTF8);
        uint[] roots = [.. rows.Read(1).Select(row => (uint)row.Values[3].Integer).Where(root => root != 0)];
        walker.Visit(1);
        foreach (uint root in roots)
        {
            walker.Expected.Add(root, (1, 0));
            walker.Visit(root);
        }

        uint largestRoot = roots.Length == 0 ? 1 : roots.Max();
        Assert.AreEqual(largestRoot, UInt32At(file, 52), "offset 52");
        Assert.IsTrue(walker.Expected.All(page => page.Value.Kind == 1 || page.Key > largestRoot), "A root comes after another page.");
        return walker.CheckEntries();
    }

    private int CheckEntries()
    {
        uint pageCount = (uint)(file.Length / pageSize);
        Assert.AreEqual(pageCount, UInt32At(file, 28), "pages");
        uint entries = (uint)(usableSize / 5);
        int mapPages = 0;
        for (uint mapPage = 2; mapPage <= pageCount; mapPage += entries + 1)
        {
            mapPages++;
            Assert.IsFalse(Expected.ContainsKey(mapPage), $"Page {mapPage} is a pointer-map page.");
            for (uint index = 0; index < entries; index++)
            {
                uint page = mapPage + 1 + index;
                int offset = (int)(((long)(mapPage - 1) * pageSize) + (5 * index));
                (byte Kind, uint Parent) entry = (file[offset], UInt32At(file, offset + 1));
                if (page > pageCount)
                {
                    Assert.AreEqual(((byte)0, 0u), entry, $"Past the last page, {page}.");
                }
                else
                {
                    Assert.IsTrue(Expected.ContainsKey(page), $"Page {page} is never used.");
                    Assert.AreEqual(Expected[page], entry, $"The entry of page {page}.");
                }
            }
        }

        Assert.HasCount((int)pageCount - 1 - mapPages, Expected);
        return mapPages;
    }

    private void Visit(uint number)
    {
        ReadOnlySpan<byte> page = file.AsSpan((int)((number - 1) * pageSize), usableSize);
        int header = number == 1 ? 100 : 0;
        byte type = page[header];
        bool isInterior = type is 0x02 or 0x05;
        int cells = BinaryPrimitives.ReadUInt16BigEndian(page[(header + 3)..]);
        for (int cell = 0; cell < cells; cell++)
        {
            int offset = BinaryPrimitives.ReadUInt16BigEndian(page[(header + (isInterior ? 12 : 8) + (2 * cell))..]);
            if (isInterior)
            {
                Child(UInt32At(file, (int)((number - 1) * pageSize) + offset), number);
                offset += 4;
            }

            if (type != 0x05)
            {
                Overflow(page, offset, number, type == 0x0D);
            }
        }

        if (isInterior)
        {
            Child(UInt32At(file, (int)((number - 1) * pageSize) + header + 8), number);
        }
    }

    private void Child(uint child, uint parent)
    {
        Expected.Add(child, (5, parent));
        Visit(child);
    }

    // 1.6: how much of a payload its cell holds, and the chain with the rest.
    private void Overflow(ReadOnlySpan<byte> page, int offset, uint number, bool isTableLeaf)
    {
        long length = SqliteVarint.Read(page, ref offset);
        if (isTableLeaf)
        {
            SqliteVarint.Read(page, ref offset);
        }

        int largest = isTableLeaf ? usableSize - 35 : ((usableSize - 12) * 64 / 255) - 23;
        if (length <= largest)
        {
            return;
        }

        int smallest = ((usableSize - 12) * 32 / 255) - 23;
        int filling = smallest + (int)((length - smallest) % (usableSize - 4));
        uint next = BinaryPrimitives.ReadUInt32BigEndian(page[(offset + (filling <= largest ? filling : smallest))..]);
        (byte Kind, uint Parent) entry = (3, number);
        while (next != 0)
        {
            Expected.Add(next, entry);
            entry = (4, next);
            next = UInt32At(file, (int)((next - 1) * pageSize));
        }
    }

    private static uint UInt32At(byte[] bytes, int offset) => BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset));
}
