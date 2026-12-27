using System.Text;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sqlite.Reading;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>
/// Writes a catalogue's tables, indexes, views and triggers, and what is kept of the file they came from, as a whole SQLite 3 database
/// file, as <c>fileformat2.html</c> describes it.
/// </summary>
internal static class SqliteDatabaseWriter
{
    /// <summary>
    /// Writes the <c>main</c> schema's tables, rows, indexes, views and triggers in the order they were made. TEMP objects are never in a
    /// database file (<c>lang_createtable.html</c> 2). The kept objects follow.
    /// </summary>
    /// <param name="catalogue">The database.</param>
    /// <param name="kept">The statistics to write beside it.</param>
    /// <param name="settings">The page size, text encoding and other header fields the file is to have.</param>
    /// <param name="file">The empty, seekable file; it is left open.</param>
    /// <exception cref="SqlException">Something in the catalogue could not be read back from a file; the message says what.</exception>
    internal static void Write(SqlCatalogue catalogue, SqliteKeptObjects kept, SqliteFileSettings settings, Stream file)
    {
        Encoding textEncoding = settings.TextEncoding;
        bool hasPointerMap = settings.AutoVacuum != SqliteAutoVacuum.None;
        SqlitePageWriter pages = new(file, settings.PageSize, settings.PageSize - settings.ReservedBytes, hasPointerMap);
        SqliteTreeWriter trees = new(pages);
        uint largestRootPage = hasPointerMap ? trees.ReserveRootPages(TreeCount(catalogue, kept)) : 0;

        // Page 1 is written last: only then are the root pages its rows name known.
        List<(long RowId, byte[] Record)> schemaRows = [];
        foreach (SqlSchemaObject schemaObject in catalogue.MainObjects)
        {
            SqliteSchemaEntry entry = new(schemaObject.Type, schemaObject.Name, schemaObject.TableName, 0, schemaObject.Sql);
            Add(entry, () =>
            {
                RequireReadableText(schemaObject, entry);
                return WriteTree(trees, schemaObject, textEncoding);
            });
        }

        foreach (SqliteStatisticsTable table in kept.Statistics)
        {
            Add(table.Entry, () => trees.WriteTable(table.Rows.Select(row => (row.RowId, SqliteRecordEncoder.Encode(row.Values, textEncoding)))));
        }

        trees.WriteTable(schemaRows, isSchemaTable: true);
        pages.WritePointerMap();
        pages.WriteDatabaseHeader(settings.ToNextHeader(pages.PageCount, largestRootPage));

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

    // The b-trees WriteTree and the statistics write, the schema table's apart.
    private static int TreeCount(SqlCatalogue catalogue, SqliteKeptObjects kept) =>
        catalogue.MainObjects.Count(schemaObject => schemaObject is SqlSchemaTable or SqlSchemaIndex) + kept.Statistics.Count;

    // 2.6: a view or trigger has no b-tree, and its root page is 0.
    private static uint WriteTree(SqliteTreeWriter trees, SqlSchemaObject schemaObject, Encoding textEncoding) => schemaObject switch
    {
        SqlSchemaTable { KeyTerms: IReadOnlyList<SqlIndexTerm> keyTerms } table => WriteRecords(trees, SqliteIndexOrder.RowsOf(keyTerms, table, textEncoding), textEncoding),
        SqlSchemaTable table => trees.WriteTable(table.Rows.Select(row => (row.RowId, SqliteRecordEncoder.Encode(StoredValues(table, row), textEncoding)))),
        SqlSchemaIndex index => WriteRecords(trees, SqliteIndexOrder.EntriesOf(index, textEncoding), textEncoding),
        _ => 0,
    };

    // 2.4 and 2.5: a WITHOUT ROWID table and an index are both a b-tree of nothing but records.
    private static uint WriteRecords(SqliteTreeWriter trees, IEnumerable<IReadOnlyList<SqlValue>> records, Encoding textEncoding) =>
        trees.WriteIndex([.. records.Select(values => SqliteRecordEncoder.Encode(values, textEncoding))]);

    // The checks the reader makes of the text: a file it would refuse to open again must not replace one it can. An index
    // that a constraint makes has no text, and a trigger's is the one the reader took it from.
    private static void RequireReadableText(SqlSchemaObject schemaObject, SqliteSchemaEntry entry)
    {
        if (entry.Sql is not null && schemaObject is not SqlSchemaTrigger)
        {
            SqliteCreateStatement.TextOf(entry);
        }
    }

    // 2.3: an INTEGER PRIMARY KEY column's value is the rowid, so its record holds NULL there.
    private static IEnumerable<SqlValue> StoredValues(SqlSchemaTable table, SqlTableRow row) =>
        row.Values.Select((value, column) => column == table.RowIdColumn ? SqlValue.Null : value);
}
