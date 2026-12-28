namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>The cells gathered for one b-tree page, and the room they leave.</summary>
/// <param name="capacity">The bytes the page has for its b-tree header, cell pointers and cells.</param>
internal sealed class SqlitePageCells(int capacity)
{
    private const int LeafHeaderLength = 8;
    private const int PointerLength = 2;

    // What a cell once deleted leaves is a freeblock, whose own fields take 4 bytes (1.6). Only an index leaf's cell can be shorter:
    // a record of one value that is NULL, 0, 1 or empty. Observed: integrity_check counts 4 for it.
    private const int ShortestCell = 4;

    private readonly List<SqliteCell> cells = [];

    /// <summary>The cells in key order.</summary>
    internal IReadOnlyList<SqliteCell> Cells => cells;

    /// <summary>The bytes taken by a leaf's header, the cell pointers and the cells.</summary>
    internal int Length { get; private set; } = LeafHeaderLength;

    /// <summary>Adds the cell when it fits; says whether it did.</summary>
    internal bool TryAdd(SqliteCell cell)
    {
        int taken = PointerLength + RoomFor(cell);
        if (Length + taken > capacity)
        {
            return false;
        }

        cells.Add(cell);
        Length += taken;
        return true;
    }

    /// <summary>The bytes a page gives a cell.</summary>
    internal static int RoomFor(SqliteCell cell) => Math.Max(cell.Bytes.Length, ShortestCell);

    /// <summary>Takes back the last cell.</summary>
    internal SqliteCell RemoveLast()
    {
        SqliteCell last = cells[^1];
        cells.RemoveAt(cells.Count - 1);
        Length -= PointerLength + RoomFor(last);
        return last;
    }
}
