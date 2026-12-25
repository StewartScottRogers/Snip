using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// The optional <c>RETURNING</c> clause of INSERT, UPDATE and DELETE (sqlite.org <c>lang_returning.html</c>): one or
/// more of <c>*</c> or <c>expr [[AS] alias]</c>, the alias a name or a 'string'. <c>table.*</c> parses and is refused
/// with <c>RETURNING may not use "TABLE.*" wildcards</c> (observed). A trigger's
/// UPDATE and DELETE take none, which is a syntax error at RETURNING (observed).
/// </summary>
internal static class SqlReturningParser
{
    /// <summary>Parses the RETURNING clause at the cursor, if there is one.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The result columns, or empty.</returns>
    internal static SqlList<SqlResultColumn> Parse(SqlStatementParser parser)
    {
        if (parser.Cursor.IsInTrigger || !parser.Cursor.TryTakeKeyword("RETURNING"))
        {
            return [];
        }

        List<SqlResultColumn> columns = [ParseColumn(parser)];
        while (parser.Cursor.TryTakeSymbol(","))
        {
            columns.Add(ParseColumn(parser));
        }

        return new SqlList<SqlResultColumn>(columns);
    }

    private static SqlResultColumn ParseColumn(SqlStatementParser parser)
    {
        SqlTokenCursor cursor = parser.Cursor;
        if (cursor.TryTakeSymbol("*"))
        {
            return new SqlStarResultColumn(null);
        }

        if (cursor.IsName && SqlTokenCursor.IsSymbol(cursor.Peek(1), ".") && SqlTokenCursor.IsSymbol(cursor.Peek(2), "*"))
        {
            throw new SqlException("RETURNING may not use \"TABLE.*\" wildcards");
        }

        int start = cursor.Current.Offset;
        SqlExpression expression = parser.Expressions.ParseExpression();
        string text = cursor.Slice(start, cursor.PreviousEnd);
        return new SqlExpressionResultColumn(expression, TakeAlias(cursor), text);
    }

    private static string? TakeAlias(SqlTokenCursor cursor) =>
        cursor.IsKeyword("AS") || SqlStatementTerms.IsNameOrString(cursor)
            ? TakeAliasAfterOptionalAs(cursor)
            : null;

    private static string TakeAliasAfterOptionalAs(SqlTokenCursor cursor)
    {
        cursor.TryTakeKeyword("AS");
        return SqlStatementTerms.TakeName(cursor);
    }
}
