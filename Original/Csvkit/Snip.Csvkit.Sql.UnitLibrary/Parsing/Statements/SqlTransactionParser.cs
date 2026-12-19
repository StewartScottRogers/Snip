using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// The transaction statements (sqlite.org <c>lang_transaction.html</c>, <c>lang_savepoint.html</c>):
/// <c>BEGIN [DEFERRED|IMMEDIATE|EXCLUSIVE] [TRANSACTION]</c>, <c>COMMIT|END [TRANSACTION]</c>,
/// <c>ROLLBACK [TRANSACTION] [TO [SAVEPOINT] name]</c>, <c>SAVEPOINT name</c> and <c>RELEASE [SAVEPOINT] name</c>.
/// Observed beyond the pages: <c>TRANSACTION</c> may be followed by a name, which is not kept (<c>BEGIN TRANSACTION x</c>
/// parses, <c>BEGIN x</c> does not).
/// </summary>
internal static class SqlTransactionParser
{
    private static readonly Dictionary<string, SqlTransactionKind> Kinds = new(StringComparer.Ordinal)
    {
        ["DEFERRED"] = SqlTransactionKind.Deferred,
        ["IMMEDIATE"] = SqlTransactionKind.Immediate,
        ["EXCLUSIVE"] = SqlTransactionKind.Exclusive,
    };

    /// <summary>Parses the BEGIN at the cursor.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The statement.</returns>
    internal static SqlStatement ParseBegin(SqlStatementParser parser)
    {
        SqlTokenCursor cursor = parser.Cursor;
        cursor.Advance();
        SqlTransactionKind kind = SqlTransactionKind.Deferred;
        if (Kinds.TryGetValue(cursor.Current.Value, out SqlTransactionKind written) && cursor.TryTakeKeyword(cursor.Current.Value))
        {
            kind = written;
        }

        SkipTransactionName(cursor);
        return new SqlBeginStatement(kind);
    }

    /// <summary>Parses the COMMIT or END at the cursor.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The statement.</returns>
    internal static SqlStatement ParseCommit(SqlStatementParser parser)
    {
        parser.Cursor.Advance();
        SkipTransactionName(parser.Cursor);
        return new SqlCommitStatement();
    }

    /// <summary>Parses the ROLLBACK at the cursor.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The statement.</returns>
    internal static SqlStatement ParseRollback(SqlStatementParser parser)
    {
        SqlTokenCursor cursor = parser.Cursor;
        cursor.Advance();
        SkipTransactionName(cursor);
        return new SqlRollbackStatement(cursor.TryTakeKeyword("TO") ? TakeSavepointName(cursor) : null);
    }

    /// <summary>Parses the SAVEPOINT at the cursor.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The statement.</returns>
    internal static SqlStatement ParseSavepoint(SqlStatementParser parser)
    {
        parser.Cursor.Advance();
        return new SqlSavepointStatement(SqlStatementTerms.TakeName(parser.Cursor));
    }

    /// <summary>Parses the RELEASE at the cursor.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The statement.</returns>
    internal static SqlStatement ParseRelease(SqlStatementParser parser)
    {
        parser.Cursor.Advance();
        return new SqlReleaseStatement(TakeSavepointName(parser.Cursor));
    }

    /// <summary>Takes an optional <c>TRANSACTION [name]</c>.</summary>
    private static void SkipTransactionName(SqlTokenCursor cursor)
    {
        if (cursor.TryTakeKeyword("TRANSACTION") && SqlStatementTerms.IsNameOrString(cursor))
        {
            SqlStatementTerms.TakeName(cursor);
        }
    }

    /// <summary><c>[SAVEPOINT] name</c>: a SAVEPOINT there is always the keyword (observed: <c>RELEASE SAVEPOINT;</c> wants a name).</summary>
    private static string TakeSavepointName(SqlTokenCursor cursor)
    {
        cursor.TryTakeKeyword("SAVEPOINT");
        return SqlStatementTerms.TakeName(cursor);
    }
}
