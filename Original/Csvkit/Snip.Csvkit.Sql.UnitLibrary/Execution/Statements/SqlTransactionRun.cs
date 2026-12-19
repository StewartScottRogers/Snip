using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>BEGIN, COMMIT, ROLLBACK [TO], SAVEPOINT and RELEASE (<c>lang_transaction.html</c>, <c>lang_savepoint.html</c>).</summary>
internal static class SqlTransactionRun
{
    /// <summary>BEGIN; DEFERRED, IMMEDIATE and EXCLUSIVE are alike with one connection.</summary>
    internal static int Begin(SqlStatementContext context) => Done(context.Catalogue.Transaction.Begin);

    /// <summary>COMMIT or END.</summary>
    internal static int Commit(SqlStatementContext context) => Done(context.Catalogue.Transaction.Commit);

    /// <summary>ROLLBACK, or ROLLBACK TO a savepoint.</summary>
    internal static int Rollback(SqlStatementContext context, SqlRollbackStatement rollback) =>
        Done(rollback.Savepoint is string name ? () => context.Catalogue.Transaction.RollbackTo(name) : context.Catalogue.Transaction.Rollback);

    /// <summary>SAVEPOINT name.</summary>
    internal static int Savepoint(SqlStatementContext context, SqlSavepointStatement savepoint) =>
        Done(() => context.Catalogue.Transaction.Savepoint(savepoint.Name));

    /// <summary>RELEASE name.</summary>
    internal static int Release(SqlStatementContext context, SqlReleaseStatement release) =>
        Done(() => context.Catalogue.Transaction.Release(release.Name));

    private static int Done(Action action)
    {
        action();
        return 0;
    }
}
