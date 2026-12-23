using System.Text;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sqlite.Reading;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>
/// Writes a catalogue's tables, indexes and views, and what is kept of the file they came from, as a whole SQLite 3 database
/// file, as <c>fileformat2.html</c> describes it.
/// </summary>
internal static class SqliteDatabaseWriter
{
    /// <summary>
    /// Writes the <c>main</c> schema's tables, rows, indexes and views in the order they were made. TEMP objects are never in a
    /// database file (<c>lang_createtable.html</c> 2). The kept objects follow, triggers last: SQLite reads a trigger only after
    /// its table.
    /// </summary>
    /// <param name="catalogue">The database.</param>
    /// <param name="kept">The triggers and statistics to write beside it.</param>
    /// <param name="settings">The page size, text encoding and other header fields the file is to have.</param>
    /// <param name="file">The empty, seekable file; it is left open.</param>
    /// <exception cref="SqlException">Something in the catalogue could not be read back from a file; the message says what.</exception>
    internal static void Write(SqlCatalogue catalogue, SqliteKeptObjects kept, SqliteFileSettings settings, Stream file)
    {
        Encoding textEncoding = settings.TextEncoding;
        SqlitePageWriter pages = new(file, settings.PageSize, settings.PageSize - settings.ReservedBytes);
        SqliteTreeWriter trees = new(pages);

        // Page 1 is written last: only then are the root pages its rows name known.
        List<(long RowId, byte[] Record)> schemaRows = [];
        foreach (SqlSchemaObject schemaObject in catalogue.MainObjects)
        {
            SqliteSchemaEntry entry = new(schemaObject.Type, schemaObject.Name, schemaObject.TableName, 0, schemaObject.Sql);
            Add(entry, () =>
            {
                RequireReadableText(entry);
                return WriteTree(trees, schemaObject, textEncoding);
            });
        }

        foreach (SqliteStatisticsTable table in kept.Statistics)
        {
            Add(table.Entry, () => trees.WriteTable(table.Rows.Select(row => (row.RowId, SqliteRecordEncoder.Encode(row.Values, textEncoding)))));
        }

        foreach (SqliteTrigger trigger in kept.Triggers)
        {
            Add(trigger.Entry, () => 0);
        }

        trees.WriteTable(schemaRows, isSchemaTable: true);
        pages.WriteDatabaseHeader(settings.ToNextHeader(pages.PageCount));

        void Add(SqliteSchemaEntry entry, Func<uint> writeTree) =>
            schemaRows.Add((schemaRows.Count + 1, SchemaRecord(entry, writeTree, textEncoding)));
    }

    private static byte[] SchemaRecord(SqliteSchemaEntry entry, Func<uint> writeTree, Encoding textEncoding)
    {
        try
        {
            uint rootPage = writeTree();
            SqlValue[] schemaRow =
            [
                SqlValue.FromText(entry.Type),
                SqlValue.FromText(entry.Name),
                SqlValue.FromText(entry.TableName),
                SqlValue.FromInteger(rootPage),
                entry.Sql is null ? SqlValue.Null : SqlValue.FromText(entry.Sql),
            ];
            return SqliteRecordEncoder.Encode(schemaRow, textEncoding);
        }
        catch (SqlException error)
        {
            throw new SqlException($"cannot write {entry.Type} {entry.Name}: {error.Message}", error);
        }
    }

    // 2.6: a view has no b-tree, and its root page is 0.
    private static uint WriteTree(SqliteTreeWriter trees, SqlSchemaObject schemaObject, Encoding textEncoding) => schemaObject switch
    {
        SqlSchemaTable table => trees.WriteTable(table.Rows.Select(row => (row.RowId, SqliteRecordEncoder.Encode(StoredValues(table, row), textEncoding)))),
        SqlSchemaIndex index => trees.WriteIndex([.. SqliteIndexOrder.EntriesOf(index, textEncoding).Select(entry => IndexRecord(entry, textEncoding))]),
        _ => 0,
    };

    // The checks the reader makes of the text: a file it would refuse to open again must not replace one it can. An index
    // that a constraint makes has no text.
    private static void RequireReadableText(SqliteSchemaEntry entry)
    {
        if (entry.Sql is not null)
        {
            SqliteCreateStatement.TextOf(entry);
        }
    }

    // 2.3: an INTEGER PRIMARY KEY column's value is the rowid, so its record holds NULL there.
    private static IEnumerable<SqlValue> StoredValues(SqlSchemaTable table, SqlTableRow row) =>
        row.Values.Select((value, column) => column == table.RowIdColumn ? SqlValue.Null : value);

    // 2.4: an entry is the indexed values, then the rowid.
    private static byte[] IndexRecord(SqlIndexEntry entry, Encoding textEncoding) =>
        SqliteRecordEncoder.Encode([.. entry.Key, SqlValue.FromInteger(entry.RowId)], textEncoding);
}
