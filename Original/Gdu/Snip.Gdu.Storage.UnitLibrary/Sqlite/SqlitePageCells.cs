using System.Buffers.Binary;

namespace Snip.Gdu.Storage.Sqlite;

/// <summary>A b-tree page being filled: its cells in key order.</summary>
/// <param name="type">The page's type, one of <see cref="SqliteFormat"/>'s.</param>
/// <param name="start">Where the b-tree header starts: 0, or after the database header on page 1.</param>
internal sealed class SqlitePageCells(byte type, int start = 0)
{
    private const int PointerLength = 2;

    private readonly List<byte[]> _cells = [];
    private int _used = start + HeaderLengthOf(type);

    /// <summary>Adds a cell after the others when it fits.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>Whether it fitted.</returns>
    public bool TryAdd(byte[] cell)
    {
        if (_used + PointerLength + cell.Length > SqlitePageWriter.PageSize)
        {
            return false;
        }

        _used += PointerLength + cell.Length;
        _cells.Add(cell);
        return true;
    }

    /// <summary>Takes the last cell off the page.</summary>
    public void RemoveLast()
    {
        _used -= PointerLength + _cells[^1].Length;
        _cells.RemoveAt(_cells.Count - 1);
    }

    /// <summary>The page's bytes: the b-tree header, the cell pointers, and the cells packed at the end.</summary>
    /// <param name="rightmostChild">An interior page's last child; not used for a leaf.</param>
    public byte[] ToPage(uint rightmostChild)
    {
        byte[] page = new byte[SqlitePageWriter.PageSize];
        int pointers = start + HeaderLengthOf(type);
        if (HeaderLengthOf(type) == 12)
        {
            BinaryPrimitives.WriteUInt32BigEndian(page.AsSpan(start + 8), rightmostChild);
        }

        int content = page.Length;
        foreach (byte[] cell in _cells)
        {
            content -= cell.Length;
            cell.CopyTo(page, content);
            BinaryPrimitives.WriteUInt16BigEndian(page.AsSpan(pointers), (ushort)content);
            pointers += PointerLength;
        }

        page[start] = type;
        BinaryPrimitives.WriteUInt16BigEndian(page.AsSpan(start + 3), (ushort)_cells.Count);
        BinaryPrimitives.WriteUInt16BigEndian(page.AsSpan(start + 5), (ushort)content);
        return page;
    }

    private static int HeaderLengthOf(byte type) => type is SqliteFormat.IndexLeaf or SqliteFormat.TableLeaf ? 8 : 12;
}
