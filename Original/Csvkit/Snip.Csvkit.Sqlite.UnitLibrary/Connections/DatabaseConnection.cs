using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Errors;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.Connections;

/// <summary>
/// A connection to the database a SQLAlchemy URL names, for csvsql's and sql2csv's <c>--db</c>: what
/// <c>create_engine(url, **options).connect()</c> gives them (SQLAlchemy 2.1.10). Only sqlite is served, in memory or in a
/// file; Snip never touches the network. Use <see cref="Session"/>, commit what is to be kept, and call <see cref="Close"/>
/// in a <c>finally</c>, as csvkit does: nothing is in the file before that.
/// </summary>
public sealed class DatabaseConnection
{
    private const string CannotOpen = "unable to open database file";

    // Null for a database in memory.
    private readonly SqliteDatabaseFile? file;

    // What the file holds, as it was read or last saved.
    private SessionContents stored;

    private DatabaseConnection(SqlSession session, SqliteDatabaseFile? file)
    {
        Session = session;
        this.file = file;
        stored = SessionContents.Of(session);
    }

    /// <summary>The session over the database.</summary>
    public SqlSession Session { get; }

    /// <summary>
    /// Connects. A database file that does not exist is created empty at once, as <c>sqlite3.connect</c> creates it. A
    /// relative path is taken from the current directory.
    /// </summary>
    /// <param name="url">The URL, such as <c>sqlite://</c>, <c>sqlite:///relative.db</c> or <c>sqlite:////absolute.db</c>.</param>
    /// <param name="engineOptions">The <c>--engine-option</c> pairs in order, their values as written.</param>
    /// <param name="clock">The session's clock.</param>
    /// <param name="files">The file system.</param>
    /// <returns>The open connection.</returns>
    /// <exception cref="PythonException">
    /// What csvkit raises, with its type's name: <c>ArgumentError</c> for a URL that is none, csvkit's own
    /// <c>ImportError</c> for another database, <c>TypeError</c> for an unknown option, <c>OperationalError</c> for a file
    /// that cannot be opened, and so on; or <c>NotImplementedError</c> for what Snip lacks. No message holds the URL's
    /// password.
    /// </exception>
    /// <exception cref="SqlException">
    /// The file is no database Snip can read. SQLite would find that at the first statement, and SQLAlchemy names it there.
    /// </exception>
    public static DatabaseConnection Open(string url, IEnumerable<KeyValuePair<string, string>> engineOptions, TimeProvider clock, ISqliteFileStore files)
    {
        ArgumentNullException.ThrowIfNull(url);
        ArgumentNullException.ThrowIfNull(engineOptions);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(files);
        EngineOptions options = EngineOptions.Parse(engineOptions);
        DatabaseUrl databaseUrl = DatabaseUrl.Parse(url);
        DatabaseDialects.RequireSqlite(databaseUrl.DriverName);
        string? path = SqliteUrl.FindPath(databaseUrl);
        options.RequireSupported(SqliteUrl.UsesQueuePool(databaseUrl));
        SqliteDatabaseFile? file = path is null ? null : OpenOrCreate(path, clock, files);
        options.RequireIsolationLevel();
        return new DatabaseConnection(file?.Session ?? new SqlSession(clock), file);
    }

    /// <summary>
    /// Checks sql2csv's <c>--execution-option</c> pairs as SQLAlchemy's <c>Connection.execution_options</c> does: only
    /// <c>isolation_level</c> is looked at (<c>engine/default.py</c> lines 894-930). Every other name is accepted, and none
    /// changes what a driver statement does on sqlite, <c>no_parameters</c> and <c>stream_results</c> included.
    /// </summary>
    /// <param name="executionOptions">The pairs in order, their values as written.</param>
    /// <exception cref="PythonException">The level is none SQLAlchemy takes or one Snip lacks, or a value is no Python expression.</exception>
    public static void RequireExecutionOptions(IEnumerable<KeyValuePair<string, string>> executionOptions)
    {
        ArgumentNullException.ThrowIfNull(executionOptions);
        Dictionary<string, object?> values = [];
        foreach ((string name, string value) in executionOptions)
        {
            values[name] = PythonLiteral.Evaluate(value);
        }

        if (values.TryGetValue("isolation_level", out object? level))
        {
            IsolationLevels.Require(level);
        }
    }

    /// <summary>Runs one statement, as <c>exec_driver_sql</c>.</summary>
    /// <param name="sql">The statement; text that holds none does nothing.</param>
    /// <returns>What it returned.</returns>
    /// <exception cref="PythonException">SQLite's error, with SQLAlchemy's class and text, which shows the statement.</exception>
    public SqlResult Execute(string sql)
    {
        try
        {
            return Session.Execute(sql);
        }
        catch (SqlException error)
        {
            throw DatabaseErrors.OfStatement(SqlStatementException.FromDriver(error, sql, SqlStatementParameters.None));
        }
    }

    /// <summary>
    /// Uses the connection, then closes it, whether or not the use failed. When both fail, the use's exception is thrown and
    /// the other is written to standard error first, so that neither is lost. A use that is cancelled saves nothing.
    /// </summary>
    /// <param name="use">What to do with the open connection.</param>
    /// <param name="standardError">Standard error.</param>
    /// <exception cref="PythonException">The database cannot be saved: see <see cref="Close"/>.</exception>
    public void UseThenClose(Action use, TextWriter standardError)
    {
        ArgumentNullException.ThrowIfNull(use);
        ArgumentNullException.ThrowIfNull(standardError);
        try
        {
            use();
        }
        catch (OperationCanceledException)
        {
            // Nothing is saved: a cancelled run leaves the database file as it found it (ADR-0589).
            throw;
        }
        catch
        {
            CloseAfterFailure(standardError);
            throw;
        }

        try
        {
            Close();
        }
        catch (SqlException error)
        {
            throw DatabaseErrors.OfClose(error);
        }
    }

    /// <summary>
    /// Rolls back a transaction still open, then saves a database file when, and only when, what is committed differs from
    /// what the file holds. So a query never writes the file, and works on one that <see cref="SqliteDatabaseFile.Save"/>
    /// would refuse. As in Python's <c>sqlite3</c>, a CREATE or DROP made while no transaction is open is committed at once
    /// and an INSERT is not.
    /// </summary>
    /// <remarks>
    /// The difference is found by comparing the tables, indexes, views, triggers and rows themselves with those the file was opened with,
    /// value by value, never from which statements ran: see <see cref="SessionContents"/>. A table dropped and made again as
    /// it was is a difference only when the file holds triggers or statistics of it, which the DROP removes.
    /// What a statement's triggers changed is among them; one with a trigger that cannot run has already failed.
    /// </remarks>
    /// <exception cref="SqlException">The file cannot be saved, and is as it was; the message says why.</exception>
    public void Close()
    {
        Session.Rollback();
        if (file is null)
        {
            return;
        }

        SessionContents committed = SessionContents.Of(Session);
        if (!committed.IsSameAs(stored) || file.HoldsWhatADropRemoves)
        {
            file.Save();
            stored = committed;
        }
    }

    private void CloseAfterFailure(TextWriter standardError)
    {
        try
        {
            Close();
        }
        catch (SqlException error)
        {
            standardError.Write($"{error.PythonClass}: {error.Message}\n");
        }
    }

    private static SqliteDatabaseFile OpenOrCreate(string path, TimeProvider clock, ISqliteFileStore files)
    {
        try
        {
            CreateIfMissing(path, files);
            return SqliteDatabaseFile.Open(path, clock, files);
        }
        catch (Exception error) when (IsCannotOpen(error))
        {
            // Raised with no statement, so exc.py's StatementError has no [SQL: ...] to add.
            throw new PythonException("OperationalError", $"(sqlite3.OperationalError) {CannotOpen}\n(Background on this error at: https://sqlalche.me/e/21/e3q8)");
        }
    }

    // System.IO refuses some paths, such as a blank one on Windows, with an ArgumentException itself, not one of its kinds.
    private static bool IsCannotOpen(Exception error) =>
        error is IOException or UnauthorizedAccessException or SqlException { Message: CannotOpen } || error.GetType() == typeof(ArgumentException);

    private static void CreateIfMissing(string path, ISqliteFileStore files)
    {
        string fullPath = files.ResolvePath(path);
        using Stream? existing = files.OpenRead(fullPath);
        if (existing is null)
        {
            // An old journal would be applied to the new file: refused before there is one.
            SqliteUnfinishedTransaction.RequireNone(files, path, fullPath);
            files.CreateNew(fullPath).Dispose();
        }
    }
}
