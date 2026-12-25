using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// Runs SQLite's DDL, DML and transaction statements over a <see cref="SqlCatalogue"/>: CREATE TABLE, INDEX,
/// VIEW and TRIGGER, DROP, INSERT, REPLACE, UPDATE, DELETE, BEGIN, COMMIT, ROLLBACK, SAVEPOINT and RELEASE. A statement is atomic: an
/// error undoes what it changed, except under FAIL (<c>lang_conflict.html</c>). Outside a transaction each statement
/// commits as it ends. SELECT runs through <see cref="SqlSelectExecutor"/>, which this executor's subqueries use too.
/// </summary>
public sealed class SqlStatementExecutor
{
    private static readonly Dictionary<Type, Func<SqlStatementContext, SqlStatement, int>> RunnersByType = new([.. SchemaRunners(), .. RowRunners(), .. TransactionRunners()]);

    /// <summary>Creates an executor over a catalogue.</summary>
    /// <param name="catalogue">The database the statements change.</param>
    /// <param name="environment">The functions, statement time, parameters and SELECT stages; its tables are replaced by the catalogue.</param>
    public SqlStatementExecutor(SqlCatalogue catalogue, SqlSelectEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(environment);
        Catalogue = catalogue;
        Select = new SqlSelectExecutor(environment with { Tables = new SqlTablesAndViews(catalogue, environment) });
    }

    /// <summary>The database the statements change.</summary>
    public SqlCatalogue Catalogue { get; }

    /// <summary>The SELECT executor over the catalogue, which runs SELECT statements and every subquery.</summary>
    public SqlSelectExecutor Select { get; }

    /// <summary>Runs one statement other than SELECT.</summary>
    /// <param name="statement">The statement.</param>
    /// <returns>How many rows it wrote, and its RETURNING clause's rows.</returns>
    /// <exception cref="SqlException">SQLite's error, after the statement's changes are undone (kept under FAIL).</exception>
    public SqlStatementResult Execute(SqlStatement statement)
    {
        ArgumentNullException.ThrowIfNull(statement);
        if (!RunnersByType.TryGetValue(statement.GetType(), out Func<SqlStatementContext, SqlStatement, int>? run))
        {
            throw new ArgumentException($"{statement.GetType().Name} is not a statement this executor runs; run a SELECT through Select.", nameof(statement));
        }

        SqlStatementOutcome outcome = new();
        int mark = Catalogue.Journal.Mark;
        try
        {
            int rowsWritten = run(new SqlStatementContext(Catalogue, Select, outcome), statement);
            return new SqlStatementResult(rowsWritten, outcome.Returned);
        }
        catch (SqlException) when (!outcome.KeepsChangesOnError)
        {
            Catalogue.Journal.UndoTo(mark);
            throw;
        }
        finally
        {
            if (!Catalogue.Transaction.IsActive)
            {
                Catalogue.Journal.Forget();
            }
        }
    }

    private static KeyValuePair<Type, Func<SqlStatementContext, SqlStatement, int>>[] SchemaRunners() =>
    [
        new(typeof(SqlCreateTableStatement), (context, statement) => SqlCreateTableRun.Run(context, (SqlCreateTableStatement)statement)),
        new(typeof(SqlCreateIndexStatement), (context, statement) => SqlCreateIndexRun.Run(context, (SqlCreateIndexStatement)statement)),
        new(typeof(SqlCreateViewStatement), (context, statement) => SqlCreateViewRun.Run(context, (SqlCreateViewStatement)statement)),
        new(typeof(SqlCreateTriggerStatement), (context, statement) => SqlCreateTriggerRun.Run(context, (SqlCreateTriggerStatement)statement)),
        new(typeof(SqlDropStatement), (context, statement) => SqlDropRun.Run(context, (SqlDropStatement)statement)),
    ];

    private static KeyValuePair<Type, Func<SqlStatementContext, SqlStatement, int>>[] RowRunners() =>
    [
        new(typeof(SqlInsertStatement), (context, statement) => SqlInsertRun.Run(context, (SqlInsertStatement)statement)),
        new(typeof(SqlUpdateStatement), (context, statement) => SqlUpdateRun.Run(context, (SqlUpdateStatement)statement)),
        new(typeof(SqlDeleteStatement), (context, statement) => SqlDeleteRun.Run(context, (SqlDeleteStatement)statement)),
    ];

    private static KeyValuePair<Type, Func<SqlStatementContext, SqlStatement, int>>[] TransactionRunners() =>
    [
        new(typeof(SqlBeginStatement), (context, _) => SqlTransactionRun.Begin(context)),
        new(typeof(SqlCommitStatement), (context, _) => SqlTransactionRun.Commit(context)),
        new(typeof(SqlRollbackStatement), (context, statement) => SqlTransactionRun.Rollback(context, (SqlRollbackStatement)statement)),
        new(typeof(SqlSavepointStatement), (context, statement) => SqlTransactionRun.Savepoint(context, (SqlSavepointStatement)statement)),
        new(typeof(SqlReleaseStatement), (context, statement) => SqlTransactionRun.Release(context, (SqlReleaseStatement)statement)),
    ];
}
