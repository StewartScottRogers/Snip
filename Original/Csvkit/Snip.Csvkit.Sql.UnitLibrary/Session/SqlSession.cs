using System.Globalization;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Compound;
using Snip.Csvkit.Sql.Execution.Grouping;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Session;

/// <summary>
/// A connection to an in-memory SQLite database, what csvsql and sql2csv call in place of SQLAlchemy's
/// <c>connection.exec_driver_sql</c>. It keeps transactions as CPython's <c>sqlite3</c> does by default (ADR-0171): an
/// INSERT, UPDATE, DELETE or REPLACE opens one when none is open, and it stays open until <see cref="Commit"/>,
/// <see cref="Rollback"/> or the SQL's own COMMIT or ROLLBACK.
/// </summary>
/// <param name="clock">Read once as each statement starts, for the time its <c>CURRENT_TIMESTAMP</c> and kin show.</param>
public sealed class SqlSession(TimeProvider clock)
{
    private readonly TimeProvider clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <summary>The database: its tables by name, as an <see cref="ITableSource"/>.</summary>
    public SqlCatalogue Catalogue { get; } = new();

    /// <summary>Whether a transaction is open, whether a statement opened it or the SQL did.</summary>
    public bool IsInTransaction => Catalogue.IsInTransaction;

    /// <summary>Runs one statement, which may end with a semicolon. Text holding no statement does nothing.</summary>
    /// <param name="sql">The statement's text; csvsql splits its --query on --sql-delimiter first.</param>
    /// <returns>The statement's column names and rows, or the rows it affected.</returns>
    /// <exception cref="SqlException">
    /// SQLite's error, or CPython's for a second statement (<c>You can only execute one statement at a time.</c>) or a
    /// parameter, which has no value here (<c>Incorrect number of bindings supplied. ...</c>).
    /// </exception>
    public SqlResult Execute(string sql)
    {
        ArgumentNullException.ThrowIfNull(sql);
        return SqlDeepStack.Run(() => ExecuteOnDeepStack(sql));
    }

    /// <summary>
    /// Whether <c>PRAGMA schema.table_info(name)</c> returns a row: a table, a view or a schema table has the name. A view's
    /// SELECT is compiled for it, and no row is read.
    /// </summary>
    /// <param name="table">The name; without a schema, <c>temp</c> is looked in and then <c>main</c>.</param>
    /// <returns>False when nothing has the name.</returns>
    /// <exception cref="SqlException">The view does not compile, such as <c>no such table: main.t</c> or <c>view v is circularly defined</c>.</exception>
    public bool HasTableOrView(SqlQualifiedName table)
    {
        ArgumentNullException.ThrowIfNull(table);
        return SqlDeepStack.Run(() => NewStatementContext().HasColumns(table));
    }

    /// <summary>Creates a table from a list of columns.</summary>
    /// <param name="table">The table's name.</param>
    /// <param name="columns">The columns, at least one.</param>
    /// <exception cref="SqlException">SQLite's error, such as <c>table t already exists</c>.</exception>
    public void CreateTable(SqlQualifiedName table, IReadOnlyList<SqlColumnDefinition> columns)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentOutOfRangeException.ThrowIfZero(columns.Count);
        SqlDeepStack.Run(() => Run(new SqlCreateTableStatement(false, false, table, new SqlList<SqlColumnDefinition>(columns), [], null, false, false)));
    }

    /// <summary>
    /// Inserts rows as <c>executemany</c> runs one INSERT per row: a row that fails leaves the rows before it in the open
    /// transaction. Each value is stored with its column's affinity, and every constraint is checked. The rows are
    /// read on another thread, while the caller waits.
    /// </summary>
    /// <param name="table">The table's name.</param>
    /// <param name="columns">The columns the values are for, at least one; <c>rowid</c> gives a row's rowid.</param>
    /// <param name="rows">The rows, each with one value per name in <paramref name="columns"/>.</param>
    /// <param name="orConflict">The algorithm of <c>INSERT OR ...</c>, or null for a plain INSERT.</param>
    /// <returns>How many rows were written; <c>OR IGNORE</c> can skip some.</returns>
    /// <exception cref="SqlException">SQLite's error, or CPython's when a row has another number of values.</exception>
    public int InsertRows(SqlQualifiedName table, IReadOnlyList<string> columns, IEnumerable<IReadOnlyList<SqlValue>> rows, SqlConflictResolution? orConflict = null)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentOutOfRangeException.ThrowIfZero(columns.Count);
        return SqlDeepStack.Run(() => InsertRowsOnDeepStack(table, columns, rows, orConflict));
    }

    /// <summary>
    /// Loads rows a database file already holds, as SQLite reads them: no constraint is checked, a row with too few values
    /// takes constant defaults or NULL, and values past the last column are dropped. Unlike SQLite, a value that is not of its
    /// STRICT table's type is an error (ADR-0351). For the file reader only: rows from
    /// anywhere else go through <see cref="InsertRows"/> or <see cref="Execute"/>, which check every constraint. The rows
    /// are read on another thread, while the caller waits.
    /// </summary>
    /// <param name="table">The table's name.</param>
    /// <param name="rows">The rows with their rowids.</param>
    /// <returns>How many rows were loaded.</returns>
    /// <exception cref="SqlException">No table has the name, or a value is not of its STRICT table's type.</exception>
    internal int LoadStoredRows(SqlQualifiedName table, IEnumerable<SqlTableRow> rows) => SqlDeepStack.Run(() =>
    {
        SqlTable target = Catalogue.RequireTable(table);
        BeginUnlessInTransaction();
        return new SqlStoredRowLoad(NewStatementContext(), target).Load(rows);
    });

    /// <summary>Commits the open transaction; does nothing when none is open, as <c>connection.commit()</c>.</summary>
    public void Commit()
    {
        if (IsInTransaction)
        {
            Catalogue.Transaction.Commit();
        }
    }

    /// <summary>Undoes the open transaction; does nothing when none is open, as <c>connection.rollback()</c>.</summary>
    public void Rollback()
    {
        if (IsInTransaction)
        {
            Catalogue.Transaction.Rollback();
        }
    }

    private static SqlInsertStatement InsertOf(SqlQualifiedName table, IReadOnlyList<string> columns, string[] parameters, SqlConflictResolution? orConflict)
    {
        SqlList<SqlExpression> values = new(parameters.Select(parameter => new SqlParameterExpression(parameter)));
        SqlSelectStatement source = new([], new SqlValuesBody([values]), [], null, null);
        return new SqlInsertStatement([], orConflict, table, null, new SqlList<string>(columns), source, [], []);
    }

    private static SqlResult ResultOf(SqlSelectResult result, int rowsAffected) =>
        new([.. result.Columns.Select(column => column.Name)], result.Rows, rowsAffected);

    private SqlResult ExecuteOnDeepStack(string sql)
    {
        SqlStatementText text = SqlStatementText.Parse(sql);
        if (text.Statement is null)
        {
            return new SqlResult([], [], 0);
        }

        SqlBindings.Require(SqlBindings.CountNeeded(sql), 0);
        if (text.BeginsTransaction)
        {
            BeginUnlessInTransaction();
        }

        return Run(text.Statement);
    }

    private int InsertRowsOnDeepStack(SqlQualifiedName table, IReadOnlyList<string> columns, IEnumerable<IReadOnlyList<SqlValue>> rows, SqlConflictResolution? orConflict)
    {
        SqlWriteTarget.Of(NewStatementContext(), table, SqlTriggerEvent.Insert, [], orConflict);
        BeginUnlessInTransaction();
        string[] parameters = [.. Enumerable.Range(1, columns.Count).Select(number => string.Create(CultureInfo.InvariantCulture, $"?{number}"))];
        SqlInsertStatement insert = InsertOf(table, columns, parameters, orConflict);
        int written = 0;
        foreach (IReadOnlyList<SqlValue> row in rows)
        {
            SqlBindings.Require(parameters.Length, row.Count);
            written += NewStatementExecutor(parameters.Zip(row).ToDictionary(pair => pair.First, pair => pair.Second)).Execute(insert).RowsWritten;
        }

        return written;
    }

    private void BeginUnlessInTransaction()
    {
        if (!IsInTransaction)
        {
            Catalogue.Transaction.Begin();
        }
    }

    private SqlResult Run(SqlStatement statement)
    {
        SqlStatementExecutor executor = NewStatementExecutor(new Dictionary<string, SqlValue>());
        if (statement is SqlSelectStatement select)
        {
            return ResultOf(executor.Select.Execute(select), 0);
        }

        SqlStatementResult result = executor.Execute(statement);
        return result.Returned is SqlSelectResult returned ? ResultOf(returned, result.RowsWritten) : new SqlResult([], [], result.RowsWritten);
    }

    private SqlStatementContext NewStatementContext() =>
        new(Catalogue, NewStatementExecutor(new Dictionary<string, SqlValue>()).Select, new SqlStatementOutcome());

    /// <summary>
    /// The executor of one run of one statement: the only place the session reads the clock, so everything that reads
    /// the environment's <see cref="SqlSelectEnvironment.StatementTime"/> sees one instant.
    /// </summary>
    private SqlStatementExecutor NewStatementExecutor(IReadOnlyDictionary<string, SqlValue> parameters) =>
        new(Catalogue, new SqlSelectEnvironment(Catalogue, SqlFunctionRegistry.BuiltIn, clock.GetUtcNow())
        {
            Parameters = parameters,
            Grouping = new SqlGroupingStage(),
            Compounds = new SqlCompoundRunner(),
            CommonTables = new SqlCommonTableBinder(),
        });
}
