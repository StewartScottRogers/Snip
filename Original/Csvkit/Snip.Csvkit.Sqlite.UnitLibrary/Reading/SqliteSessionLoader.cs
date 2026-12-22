using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>
/// Makes the schema's tables, indexes and views in an empty session and fills the tables. No view's SELECT
/// runs here. Index b-trees are not read: the session
/// builds an index's keys from its table's rows.
/// </summary>
internal sealed class SqliteSessionLoader(SqlSession session, SqliteTableRows rows)
{
    /// <summary>
    /// The most values that records may leave to their columns' defaults. Those take no room in the file, so without a
    /// limit a small file of short records under a wide table would fill the memory.
    /// </summary>
    internal const long MostMissingValues = 50_000_000;

    private const string SequenceTable = "sqlite_sequence";
    private const string InternalPrefix = "sqlite_";

    private static readonly string[] RowIdNames = ["rowid", "oid", "_rowid_"];

    private long missingValues;

    /// <summary>Loads the whole schema and commits; returns the entries the session does not hold.</summary>
    /// <exception cref="SqlException">Something in the file is malformed, or the session cannot hold it.</exception>
    internal IReadOnlyList<SqliteSchemaEntry> Load(IReadOnlyList<SqliteSchemaEntry> schema)
    {
        SqliteSchemaEntry[] sequence = [.. schema.Where(entry => entry.Type == "table" && IsNamed(entry, SequenceTable)).Take(1)];
        Array.ForEach(sequence, _ => MakeSequenceTable());
        foreach (SqliteSchemaEntry table in MadeByUser(schema, "table"))
        {
            Run(table);
            Fill(table);
        }

        // An index made with a UNIQUE or PRIMARY KEY constraint has no text (2.6.2): CREATE TABLE has made it already.
        foreach (SqliteSchemaEntry index in MadeByUser(schema, "index"))
        {
            Run(index);
        }

        // By reference: a damaged file may repeat a row, and only the first is loaded.
        HashSet<SqliteSchemaEntry> views = new(ReferenceEqualityComparer.Instance);
        views.UnionWith(schema.Where(entry => entry.Type == "view" && TryRun(entry)));
        Array.ForEach(sequence, RestoreSequences);
        session.Commit();
        return [.. schema.Where(entry => !views.Contains(entry) && IsNotLoaded(entry))];
    }

    private static IEnumerable<SqliteSchemaEntry> MadeByUser(IReadOnlyList<SqliteSchemaEntry> schema, string type) =>
        schema.Where(entry => entry.Type == type && !IsInternal(entry));

    private static bool IsNamed(SqliteSchemaEntry entry, string name) => string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase);

    // 2.6.2: only SQLite makes objects whose names begin with sqlite_.
    private static bool IsInternal(SqliteSchemaEntry entry) => entry.Name.StartsWith(InternalPrefix, StringComparison.OrdinalIgnoreCase);

    private static bool IsNotLoaded(SqliteSchemaEntry entry) => entry.Type switch
    {
        "table" => IsInternal(entry) && !IsNamed(entry, SequenceTable),
        "index" => false,
        _ => true,
    };

    // The name is reserved, but a session makes the table with its first AUTOINCREMENT table and keeps it after a DROP,
    // as SQLite does (autoinc.html), so a file may hold it with no such table left.
    private void MakeSequenceTable()
    {
        session.Execute("CREATE TABLE sequence_maker(id INTEGER PRIMARY KEY AUTOINCREMENT)");
        session.Execute("DROP TABLE sequence_maker");
    }

    // Filling the AUTOINCREMENT tables has noted their largest rowids; the file's own rows replace those.
    private void RestoreSequences(SqliteSchemaEntry sequence)
    {
        session.Execute($"DELETE FROM {SequenceTable}");
        Fill(sequence);
    }

    private void Run(SqliteSchemaEntry entry) => Attempt(entry, () => session.Execute(SqliteCreateStatement.TextOf(entry)));

    // A view holds no rows, so one the session cannot hold (its SELECT may be outside the Sql library's subset) keeps no
    // table from being read. The caller is told of it instead.
    private bool TryRun(SqliteSchemaEntry view)
    {
        try
        {
            Run(view);
            return true;
        }
        catch (SqlException)
        {
            return false;
        }
    }

    private void Fill(SqliteSchemaEntry entry)
    {
        SqlQualifiedName name = new("main", entry.Name);
        session.Catalogue.TryFindTable(name, out SqlTableContents? table);
        string[] columns = [.. table!.Columns.Select(column => column.Name)];
        SqliteTableRow[] stored = [.. rows.Read(entry.RootPage)];
        RequireFewMissing(columns.Length, stored);
        string rowIdName = Array.Find(RowIdNames, candidate => !columns.Contains(candidate, StringComparer.OrdinalIgnoreCase))
            ?? throw new SqlException($"cannot load table {entry.Name}: its columns rowid, oid and _rowid_ hide its rowids");

        // 2.1: a record may be short, after ALTER TABLE ADD COLUMN; the columns it lacks take their defaults. SQLite
        // ignores values past the last column (observed).
        foreach (IGrouping<int, SqliteTableRow> group in stored.GroupBy(row => Math.Min(row.Values.Length, columns.Length)))
        {
            // The rowid comes first, so that it wins over the NULL an INTEGER PRIMARY KEY's own column holds (2.3).
            string[] given = [rowIdName, .. columns.Take(group.Key)];
            IEnumerable<SqlValue[]> values = group.Select(row => (SqlValue[])[SqlValue.FromInteger(row.RowId), .. row.Values.Take(group.Key)]);
            Attempt(entry, () => session.InsertRows(name, given, values));
        }
    }

    private void RequireFewMissing(int columnCount, SqliteTableRow[] stored)
    {
        missingValues += stored.Sum(row => (long)Math.Max(0, columnCount - row.Values.Length));
        if (missingValues > MostMissingValues)
        {
            throw new SqlException($"the database's records leave out more than {MostMissingValues} values");
        }
    }

    private static void Attempt(SqliteSchemaEntry entry, Action load)
    {
        try
        {
            load();
        }
        catch (SqlException error)
        {
            throw new SqlException($"cannot load {entry.Type} {entry.Name}: {error.Message}", error);
        }
    }
}
