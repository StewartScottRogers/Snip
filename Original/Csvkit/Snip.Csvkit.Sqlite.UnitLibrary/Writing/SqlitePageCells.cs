namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>The cells gathered for one b-tree page, and the room they leave.</summary>
/// <param name="capacity">The bytes the page has for its b-tree header, cell pointers and cells.</param>
internal sealed class SqlitePageCells(int capacity)
{
    private const int LeafHeaderLength = 8;
    private const int PointerLength = 2;

    private readonly List<byte[]> cells = [];

    /// <summary>The cells in key order.</summary>
    internal IReadOnlyList<byte[]> Cells => cells;

    /// <summary>The bytes taken by a leaf's header, the cell pointers and the cells.</summary>
    internal int Length { get; private set; } = LeafHeaderLength;

    /// <summary>Adds the cell when it fits; says whether it did.</summary>
    internal bool TryAdd(byte[] cell)
    {
        if (Length + PointerLength + cell.Length > capacity)
        {
            return false;
        }

        cells.Add(cell);
        Length += PointerLength + cell.Length;
        return true;
    }

    /// <summary>Takes back the last cell.</summary>
    internal byte[] RemoveLast()
    {
        byte[] last = cells[^1];
        cells.RemoveAt(cells.Count - 1);
        Length -= PointerLength + last.Length;
        return last;
    }
}
