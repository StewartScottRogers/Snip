using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// <c>[WITH ...] INSERT [OR algorithm] INTO [schema.]table [AS alias] [(column, ...)] rows [RETURNING ...]</c>, or
/// <c>REPLACE INTO ...</c> (sqlite.org <c>lang_insert.html</c>). The rows are <c>DEFAULT VALUES</c>, or a SELECT (a
/// <c>VALUES</c> list being one) followed by any upsert clauses (<see cref="SqlUpsertParser"/>); <c>DEFAULT VALUES</c>
/// takes no upsert (observed: a syntax error at its <c>ON</c>). In a trigger, <c>AS alias</c> and <c>DEFAULT VALUES</c> are
/// syntax errors, and RETURNING is <c>cannot use RETURNING in a trigger</c> (observed).
/// </summary>
internal static class SqlInsertParser
{
    /// <summary>Parses the INSERT or REPLACE at the cursor.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <param name="with">The common table expressions before it, or empty.</param>
    /// <returns>The statement.</returns>
    internal static SqlStatement Parse(SqlStatementParser parser, SqlList<SqlCommonTableExpression> with)
    {
        SqlTokenCursor cursor = parser.Cursor;
        SqlConflictResolution? orConflict = TakeVerb(cursor);
        cursor.ExpectKeyword("INTO");
        SqlQualifiedName table = SqlStatementTerms.TakeWrittenTable(cursor);
        string? alias = cursor.IsInTrigger ? null : SqlStatementTerms.TakeAlias(cursor);
        SqlList<string> columns = cursor.IsSymbol("(") ? SqlStatementTerms.TakeNameList(cursor) : [];
        if (!cursor.IsInTrigger && cursor.TryTakeKeyword("DEFAULT"))
        {
            cursor.ExpectKeyword("VALUES");
            return new SqlInsertStatement(with, orConflict, table, alias, columns, null, [], SqlReturningParser.Parse(parser));
        }

        SqlSelectStatement source = SqlStatementTerms.ParseSelect(parser);
        SqlList<SqlUpsertClause> upserts = SqlUpsertParser.Parse(parser);
        RequireNoReturningInTrigger(cursor);
        return new SqlInsertStatement(with, orConflict, table, alias, columns, source, upserts, SqlReturningParser.Parse(parser));
    }

    private static void RequireNoReturningInTrigger(SqlTokenCursor cursor)
    {
        if (cursor.IsInTrigger && cursor.IsKeyword("RETURNING"))
        {
            throw new SqlException("cannot use RETURNING in a trigger");
        }
    }

    /// <summary><c>REPLACE</c> (the REPLACE algorithm), <c>INSERT OR algorithm</c>, or <c>INSERT</c> (none).</summary>
    private static SqlConflictResolution? TakeVerb(SqlTokenCursor cursor)
    {
        if (cursor.TryTakeKeyword("REPLACE"))
        {
            return SqlConflictResolution.Replace;
        }

        cursor.ExpectKeyword("INSERT");
        return cursor.TryTakeKeyword("OR") ? SqlStatementTerms.TakeConflictResolution(cursor) : null;
    }
}
