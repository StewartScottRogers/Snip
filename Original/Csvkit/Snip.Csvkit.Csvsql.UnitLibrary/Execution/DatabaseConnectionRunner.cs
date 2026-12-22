using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agatesql.Loading;
using Snip.Csvkit.Agatesql.Tables;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Errors;
using Snip.Csvkit.Sqlite.Connections;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Csvsql.Execution;

/// <summary>
/// csvsql's run with a connection (csvkit 2.2.0 <c>csvsql.py</c> lines 146-267): connects, loads every input's table with
/// the <c>--before-insert</c> and <c>--after-insert</c> statements around it, runs <c>--query</c>, and commits once, at the
/// very end. A run that fails commits nothing, and what is not committed is undone, but a CREATE or DROP that ran before
/// the first row was inserted stays: Python's <c>sqlite3</c> commits those by themselves (ADR-0171).
/// </summary>
/// <param name="clock">The clock SQL's date and time functions read.</param>
/// <param name="files">The file system of the database file.</param>
public sealed class DatabaseConnectionRunner(TimeProvider clock, ISqliteFileStore files) : IConnectionRunner
{
    /// <inheritdoc/>
    public int Run(CsvsqlConnectionRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        DatabaseConnection connection = Connect(run.Options);
        connection.UseThenClose(() => LoadThenQuery(run, connection), run.StandardError);
        return 0;
    }

    /// <summary>Lines 146-159, before any CSV file is read.</summary>
    private DatabaseConnection Connect(CsvsqlOptions options)
    {
        try
        {
            return DatabaseConnection.Open(options.ConnectionString!, options.EngineOptions, clock, files);
        }
        catch (SqlException error)
        {
            throw DatabaseErrors.OfUnreadableDatabase(error, string.Empty);
        }
    }

    /// <summary><c>_failsafe_main</c>, lines 171-267.</summary>
    private static void LoadThenQuery(CsvsqlConnectionRun run, DatabaseConnection connection)
    {
        foreach (CsvsqlInput input in run.Inputs)
        {
            string tableName = run.TableNames.Next(input.Path);
            AgateTable table = run.TableReader.Read(input);

            // agate's Table.__len__ makes a table with no rows false (line 206): nothing at all runs for it.
            if (table.Rows.Count > 0)
            {
                Load(run.Options, connection, tableName, table);
            }
        }

        if (run.Options.Queries is not null)
        {
            CsvsqlQueries.Run(run, connection, run.Options.Queries);
        }

        connection.Session.Commit();
    }

    /// <summary>Lines 208-230.</summary>
    private static void Load(CsvsqlOptions options, DatabaseConnection connection, string tableName, AgateTable table)
    {
        RunStatements(connection, options.BeforeInsert, options.SqlDelimiter);
        try
        {
            AgateSqlTableLoader.Load(table, connection.Session, TableOptionsOf(options, tableName), LoadOptionsOf(options));
        }
        catch (SqlStatementException error)
        {
            throw DatabaseErrors.OfStatement(error);
        }

        RunStatements(connection, options.AfterInsert, options.SqlDelimiter);
    }

    /// <summary>Lines 208-210 and 228-230: every piece runs, a blank one too, which does nothing.</summary>
    private static void RunStatements(DatabaseConnection connection, string? statements, string delimiter)
    {
        if (string.IsNullOrEmpty(statements))
        {
            return;
        }

        foreach (string statement in CsvsqlQueries.Split(statements, delimiter))
        {
            connection.Execute(statement);
        }
    }

    private static AgateSqlTableOptions TableOptionsOf(CsvsqlOptions options, string tableName) => new(tableName)
    {
        DbSchema = options.DbSchema,
        Constraints = !options.NoConstraints,
        UniqueConstraint = options.UniqueConstraint,
        MinColLen = options.MinColLen,
        ColLenMultiplier = options.ColLenMultiplier,
    };

    private static AgateSqlLoadOptions LoadOptionsOf(CsvsqlOptions options) => new()
    {
        Overwrite = options.Overwrite,
        Create = !options.NoCreate,
        CreateIfNotExists = options.CreateIfNotExists,
        Insert = options.Insert,
        Prefixes = options.Prefixes,
        ChunkSize = options.ChunkSize,
    };
}
