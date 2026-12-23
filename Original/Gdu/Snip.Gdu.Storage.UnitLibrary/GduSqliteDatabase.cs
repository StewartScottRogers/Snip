using System.Buffers.Binary;
using Snip.Gdu.Storage.Sqlite;

namespace Snip.Gdu.Storage;

/// <summary>The SQLite database gdu 6.0.0 keeps an analysis in: its tables <c>items</c> and <c>metadata</c>, written whole and read whole.</summary>
internal static class GduSqliteDatabase
{
    /// <summary>The metadata key of the <see cref="AnalysisRecord"/>.</summary>
    public const string AnalysisKey = "analysis";

    /// <summary>The metadata key of the scanned root's path.</summary>
    public const string RootPathKey = "top_dir_path";

    private const string ItemsTable = "items";
    private const string MetadataTable = "metadata";

    // The SQLite release the pinned gdu links, which wrote the databases this follows.
    private const uint SqliteVersion = 3054001;

    // Each statement as SQLite keeps it in gdu's databases.
    private const string CreateItems =
        "CREATE TABLE items (\n\t\tid          INTEGER PRIMARY KEY,\n\t\tparent_id   INTEGER REFERENCES items(id),\n"
        + "\t\tname        TEXT NOT NULL,\n\t\tis_dir      INTEGER NOT NULL,\n\t\tsize        INTEGER NOT NULL,\n"
        + "\t\tusage       INTEGER NOT NULL,\n\t\tmtime       INTEGER NOT NULL,\n\t\titem_count  INTEGER NOT NULL DEFAULT 1,\n"
        + "\t\tmli         INTEGER NOT NULL DEFAULT 0,\n\t\tflag        TEXT NOT NULL DEFAULT ' '\n\t)";

    private const string CreateItemsIndex = "CREATE INDEX idx_items_parent_name ON items(parent_id, name)";
    private const string CreateMetadata = "CREATE TABLE metadata (\n\t\tkey   TEXT PRIMARY KEY,\n\t\tvalue TEXT\n\t)";

    /// <summary>Writes a database.</summary>
    /// <param name="stream">An empty, seekable stream.</param>
    /// <param name="analysis">What it holds, or <see langword="null"/> for a database without an analysis.</param>
    /// <param name="items">The rows of the analysis, in id order.</param>
    public static void Write(Stream stream, AnalysisRecord? analysis, IReadOnlyList<StoredItem> items)
    {
        SqlitePageWriter pages = new(stream);
        SqliteTreeWriter trees = new(pages);

        (long itemsRoot, long itemsIndexRoot) = WriteItems(trees, items);
        (long metadataRoot, long metadataIndexRoot) = WriteMetadata(trees, analysis);

        SqlitePageCells schema = new(SqliteFormat.TableLeaf, SqliteFormat.HeaderLength);
        schema.TryAdd(trees.TableLeafCell(1, SqliteRecord.Encode("table", ItemsTable, ItemsTable, itemsRoot, CreateItems)));
        schema.TryAdd(trees.TableLeafCell(2, SqliteRecord.Encode("index", "idx_items_parent_name", ItemsTable, itemsIndexRoot, CreateItemsIndex)));
        schema.TryAdd(trees.TableLeafCell(3, SqliteRecord.Encode("table", MetadataTable, MetadataTable, metadataRoot, CreateMetadata)));
        schema.TryAdd(trees.TableLeafCell(4, SqliteRecord.Encode("index", "sqlite_autoindex_metadata_1", MetadataTable, metadataIndexRoot, null)));
        byte[] first = schema.ToPage(0);
        WriteHeader(first, pages.LastPage);
        pages.WriteFirst(first);
    }

    /// <summary>Reads the metadata.</summary>
    /// <param name="database">The database.</param>
    /// <returns>Each key's value.</returns>
    /// <exception cref="SqliteCorruptException">The table is malformed.</exception>
    public static IReadOnlyDictionary<string, string> ReadMetadata(SqliteDatabaseReader database)
    {
        Dictionary<string, string> metadata = new(StringComparer.Ordinal);
        foreach ((_, object?[] values) in database.ReadTable(MetadataTable))
        {
            (string key, string value) = values is [string first, string second] ? (first, second) : throw new SqliteCorruptException();
            metadata[key] = value;
        }

        return metadata;
    }

    /// <summary>Reads the rows of the analysis.</summary>
    /// <param name="database">The database.</param>
    /// <returns>The rows in id order.</returns>
    /// <exception cref="SqliteCorruptException">The table is malformed, or not the one gdu creates.</exception>
    public static IEnumerable<StoredItem> ReadItems(SqliteDatabaseReader database) =>
        database.ReadTable(ItemsTable).Select(row => ItemOf(row.RowId, row.Values));

    /// <summary>Finds a table gdu does not create, which makes the database someone else's.</summary>
    /// <param name="database">The database.</param>
    /// <returns>The first such table's name, or <see langword="null"/>.</returns>
    public static string? FindForeignTable(SqliteDatabaseReader database) =>
        database.TableRoots.Select(table => table.Name).FirstOrDefault(name => name is not (ItemsTable or MetadataTable) && !name.StartsWith("sqlite_", StringComparison.Ordinal));

    private static (long Table, long Index) WriteItems(SqliteTreeWriter trees, IReadOnlyList<StoredItem> items) => (
        trees.WriteTable(items.Select(item => (item.Id, RowOf(item)))),
        trees.WriteIndex(items.Order(StoredItemOrder.Instance).Select(item => SqliteRecord.Encode(item.ParentId, item.Name, item.Id))));

    private static (long Table, long Index) WriteMetadata(SqliteTreeWriter trees, AnalysisRecord? analysis)
    {
        // gdu replaces the first record it wrote, rowid 1, with the last one, rowid 3.
        (long RowId, string Key, string Value)[] rows = analysis is null ? [] : [(2, RootPathKey, analysis.Root), (3, AnalysisKey, analysis.ToJson())];
        return (
            trees.WriteTable(rows.Select(row => (row.RowId, SqliteRecord.Encode(row.Key, row.Value)))),
            trees.WriteIndex(rows.OrderBy(row => row.Key, StringComparer.Ordinal).Select(row => SqliteRecord.Encode(row.Key, row.RowId))));
    }

    // An INTEGER PRIMARY KEY is the rowid, and stored as NULL.
    private static byte[] RowOf(StoredItem item) => SqliteRecord.Encode(
        null,
        item.ParentId,
        item.Name,
        item.IsDirectory ? 1L : 0L,
        item.ApparentSize,
        item.DiskUsage,
        item.ModificationTime,
        item.ItemCount,
        (long)item.Inode,
        item.Flag.ToString());

    private static StoredItem ItemOf(long id, object?[] values)
    {
        const int ColumnCount = 10;
        if (values.Length != ColumnCount)
        {
            throw new SqliteCorruptException();
        }

        string flag = Column<string>(values, 9);
        return new StoredItem(
            id,
            values[1] is null ? null : Column<long>(values, 1),
            Column<string>(values, 2),
            Column<long>(values, 3) == 1,
            Column<long>(values, 4),
            Column<long>(values, 5),
            Column<long>(values, 6),
            Column<long>(values, 7),
            (ulong)Column<long>(values, 8),
            flag.Length > 0 ? flag[0] : ' ');
    }

    private static T Column<T>(object?[] values, int index) => values[index] is T value ? value : throw new SqliteCorruptException();

    private static void WriteHeader(byte[] page, uint pageCount)
    {
        SqliteFormat.Magic.CopyTo(page);
        BinaryPrimitives.WriteUInt16BigEndian(page.AsSpan(16), SqlitePageWriter.PageSize);

        // Rollback journal for writing and reading, then the three payload fractions the format fixes.
        ReadOnlySpan<byte> versionsAndFractions = [1, 1, 0, 64, 32, 32];
        versionsAndFractions.CopyTo(page.AsSpan(18));
        const uint ChangeCounter = 1;
        (int Offset, uint Value)[] fields =
        [
            (24, ChangeCounter),
            (28, pageCount),
            (40, 1), // schema cookie
            (44, 4), // schema format
            (56, 1), // UTF-8
            (92, ChangeCounter), // the change the version below was written at
            (96, SqliteVersion),
        ];
        foreach ((int offset, uint value) in fields)
        {
            BinaryPrimitives.WriteUInt32BigEndian(page.AsSpan(offset), value);
        }
    }
}
