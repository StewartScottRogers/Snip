using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// <c>[WITH ...] DELETE FROM qualified-table [WHERE expr] [RETURNING ...]</c> (sqlite.org <c>lang_delete.html</c>).
/// ORDER BY and LIMIT need a compile-time option SQLite's default build leaves out, so they are a syntax error at ORDER
/// or LIMIT (observed).
/// </summary>
internal static class SqlDeleteParser
{
    /// <summary>Parses the DELETE at the cursor.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <param name="with">The common table expressions before it, or empty.</param>
    /// <returns>The statement.</returns>
    internal static SqlStatement Parse(SqlStatementParser parser, SqlList<SqlCommonTableExpression> with)
    {
        parser.Cursor.ExpectKeyword("DELETE");
        parser.Cursor.ExpectKeyword("FROM");
        (SqlQualifiedName table, string? alias) = SqlQualifiedTableParser.Parse(parser.Cursor);
        SqlExpression? where = SqlStatementTerms.ParseWhere(parser);
        return new SqlDeleteStatement(with, table, alias, where, SqlReturningParser.Parse(parser));
    }
}
