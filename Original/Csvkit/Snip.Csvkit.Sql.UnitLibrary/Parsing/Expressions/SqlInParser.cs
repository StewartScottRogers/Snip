using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Expressions;

/// <summary>
/// Parses the right side of <c>[NOT] IN</c> (sqlite.org <c>lang_expr.html</c> section 8): a parenthesized list, possibly
/// empty; a parenthesized SELECT; or a table name or table-valued function call.
/// </summary>
internal static class SqlInParser
{
    /// <summary>Parses from the <c>IN</c> keyword at the cursor.</summary>
    /// <param name="parser">The expression parser.</param>
    /// <param name="operand">The value tested, on the left.</param>
    /// <param name="isNegated">True for <c>NOT IN</c>.</param>
    /// <returns>The IN expression.</returns>
    internal static SqlExpression Parse(SqlExpressionParser parser, SqlExpression operand, bool isNegated)
    {
        SqlTokenCursor cursor = parser.Cursor;
        cursor.Advance();
        if (!cursor.TryTakeSymbol("("))
        {
            return ParseTable(parser, operand, isNegated);
        }

        if (SqlPrimaryParser.IsSelectStart(cursor))
        {
            SqlInSelectExpression inSelect = new(operand, isNegated, parser.SelectParser.ParseSelect(cursor));
            cursor.ExpectSymbol(")");
            return parser.Measure(inSelect);
        }

        return parser.Measure(new SqlInListExpression(operand, isNegated, ParseArgumentsAfterParenthesis(parser)));
    }

    /// <summary>Parses the rest of a parenthesized list, possibly empty, whose <c>(</c> is already taken, and its <c>)</c>.</summary>
    /// <param name="parser">The expression parser.</param>
    /// <returns>The expressions.</returns>
    internal static SqlList<SqlExpression> ParseArgumentsAfterParenthesis(SqlExpressionParser parser)
    {
        if (parser.Cursor.TryTakeSymbol(")"))
        {
            return [];
        }

        SqlList<SqlExpression> values = parser.ParseExpressionList();
        parser.Cursor.ExpectSymbol(")");
        return values;
    }

    private static SqlInTableExpression ParseTable(SqlExpressionParser parser, SqlExpression operand, bool isNegated)
    {
        SqlTokenCursor cursor = parser.Cursor;
        string first = cursor.TakeName();
        SqlQualifiedName table = cursor.TryTakeSymbol(".") ? new SqlQualifiedName(first, cursor.TakeName()) : new SqlQualifiedName(null, first);
        SqlList<SqlExpression>? arguments = cursor.TryTakeSymbol("(") ? ParseArgumentsAfterParenthesis(parser) : null;
        return parser.Measure(new SqlInTableExpression(operand, isNegated, table, arguments));
    }
}
