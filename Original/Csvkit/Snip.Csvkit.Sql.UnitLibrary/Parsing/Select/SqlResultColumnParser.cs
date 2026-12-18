using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Select;

/// <summary>
/// Parses a SELECT's result columns (sqlite.org <c>syntax/result-column.html</c>): <c>*</c>, <c>table.*</c>, or an
/// expression with an optional alias. Only one name may qualify a star: <c>main.t.*</c> is SQLite's syntax error at
/// <c>*</c> (observed).
/// </summary>
internal static class SqlResultColumnParser
{
    /// <summary>Parses one or more result columns separated by commas.</summary>
    /// <param name="expressions">The expression parser, on the shared cursor.</param>
    /// <returns>The columns, in order.</returns>
    /// <exception cref="SqlException">A column is malformed, or is a window function: SQLite's syntax error.</exception>
    internal static SqlList<SqlResultColumn> ParseList(SqlExpressionParser expressions)
    {
        List<SqlResultColumn> columns = [Parse(expressions)];
        while (expressions.Cursor.TryTakeSymbol(","))
        {
            columns.Add(Parse(expressions));
        }

        return new SqlList<SqlResultColumn>(columns);
    }

    private static SqlResultColumn Parse(SqlExpressionParser expressions)
    {
        SqlTokenCursor cursor = expressions.Cursor;
        if (cursor.TryTakeSymbol("*"))
        {
            return new SqlStarResultColumn(null);
        }

        if (cursor.IsName && SqlTokenCursor.IsSymbol(cursor.Peek(1), ".") && SqlTokenCursor.IsSymbol(cursor.Peek(2), "*"))
        {
            string table = SqlTokenCursor.NameOf(cursor.Advance());
            cursor.Advance();
            cursor.Advance();
            return new SqlStarResultColumn(table);
        }

        return ParseExpressionColumn(expressions);
    }

    private static SqlExpressionResultColumn ParseExpressionColumn(SqlExpressionParser expressions)
    {
        SqlTokenCursor cursor = expressions.Cursor;
        int start = cursor.Current.Offset;
        SqlExpression expression = expressions.ParseExpression();
        string text = cursor.Slice(start, cursor.PreviousEnd);
        if (SqlSubsetRefusals.IsWindowOver(cursor))
        {
            throw cursor.SyntaxError();
        }

        return new SqlExpressionResultColumn(expression, SqlAliasParser.TryParse(cursor), text);
    }
}
