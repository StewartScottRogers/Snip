using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// <c>[WITH ...] UPDATE [OR algorithm] qualified-table SET ... [FROM ...] [WHERE expr] [RETURNING ...]</c> (sqlite.org
/// <c>lang_update.html</c>). ORDER BY and LIMIT need a compile-time option SQLite's default build leaves out, so they are
/// a syntax error at ORDER or LIMIT (observed).
/// </summary>
internal static class SqlUpdateParser
{
    /// <summary>Parses the UPDATE at the cursor.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <param name="with">The common table expressions before it, or empty.</param>
    /// <returns>The statement.</returns>
    internal static SqlStatement Parse(SqlStatementParser parser, SqlList<SqlCommonTableExpression> with)
    {
        parser.Cursor.ExpectKeyword("UPDATE");
        SqlConflictResolution? orConflict = parser.Cursor.TryTakeKeyword("OR") ? SqlStatementTerms.TakeConflictResolution(parser.Cursor) : null;
        (SqlQualifiedName table, string? alias) = SqlQualifiedTableParser.Parse(parser.Cursor);
        parser.Cursor.ExpectKeyword("SET");
        SqlList<SqlAssignment> assignments = SqlAssignmentListParser.Parse(parser);
        SqlTableSource? from = parser.Cursor.TryTakeKeyword("FROM") ? parser.Clauses.ParseFrom(parser.Cursor) : null;
        SqlExpression? where = SqlStatementTerms.ParseWhere(parser);
        return new SqlUpdateStatement(with, orConflict, table, alias, assignments, from, where, SqlReturningParser.Parse(parser));
    }
}
