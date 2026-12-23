using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Execution.Statements;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>
/// What a file holds that its session does not, but that can be written back beside the session's contents: the tables of
/// ANALYZE's results (ADR-0299).
/// </summary>
internal sealed class SqliteKeptObjects
{
    // The session's objects when these were kept, to tell by reference which it has dropped since, also where another of
    // the same name was made.
    private readonly IReadOnlyList<SqlSchemaObject> sessionObjects;

    private SqliteKeptObjects(IReadOnlyList<SqlSchemaObject> sessionObjects, IReadOnlyList<SqliteStatisticsTable> statistics)
    {
        this.sessionObjects = sessionObjects;
        Statistics = statistics;
    }

    /// <summary>Nothing kept, as for a new database.</summary>
    internal static SqliteKeptObjects None { get; } = new([], []);

    /// <summary>The tables of ANALYZE's results.</summary>
    internal IReadOnlyList<SqliteStatisticsTable> Statistics { get; }

    /// <summary>The schema rows of everything kept.</summary>
    internal IEnumerable<SqliteSchemaEntry> Entries => Statistics.Select(table => table.Entry);

    /// <summary>
    /// Keeps what can be kept of the schema rows the session does not hold. One that is damaged or repeats
    /// another is left out, and the caller finds it missing from <see cref="Entries"/>.
    /// </summary>
    /// <param name="notHeld">The schema rows.</param>
    /// <param name="catalogue">The session's catalogue, with every table filled.</param>
    /// <param name="rows">The file's rows, all of whose other tables have been read.</param>
    internal static SqliteKeptObjects Of(IReadOnlyList<SqliteSchemaEntry> notHeld, SqlCatalogue catalogue, SqliteTableRows rows) => new(
        catalogue.MainObjects,
        [.. notHeld.Where(SqliteStatisticsTable.IsOne).DistinctBy(entry => entry.Name).Select(entry => TryRead(entry, rows)).OfType<SqliteStatisticsTable>()]);

    /// <summary>
    /// What is left of these after the session's DROP statements, as SQLite leaves it: a dropped table or index takes
    /// its statistics along.
    /// </summary>
    internal SqliteKeptObjects RemainingIn(SqlCatalogue catalogue)
    {
        IReadOnlyList<SqlSchemaObject> current = catalogue.MainObjects;
        HashSet<SqlSchemaObject> dropped = [.. sessionObjects.Except(current)];
        HashSet<string> tables = [.. dropped.OfType<SqlSchemaTable>().Select(table => table.Name)];
        HashSet<string> indexes = [.. dropped.OfType<SqlSchemaIndex>().Select(index => index.Name)];
        return new SqliteKeptObjects(current, [.. Statistics.Select(table => table.Without(tables, indexes))]);
    }

    /// <summary>Whether these hold as many statistics as others that are left of them, or that they are left of.</summary>
    internal bool HasAsManyAs(SqliteKeptObjects other) =>
        Statistics.Sum(table => (long)table.Rows.Count) == other.Statistics.Sum(table => (long)table.Rows.Count);

    // SQLite answers queries from a file whose statistics are damaged (observed), so they keep no table from being read.
    private static SqliteStatisticsTable? TryRead(SqliteSchemaEntry entry, SqliteTableRows rows)
    {
        try
        {
            return new SqliteStatisticsTable(entry, [.. rows.Read(entry.RootPage)]);
        }
        catch (SqlException)
        {
            return null;
        }
    }
}
