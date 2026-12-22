using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Expressions;

/// <summary>
/// Parses a function call after its name (sqlite.org <c>lang_expr.html</c> section 15, <c>lang_aggfunc.html</c>):
/// <c>(*)</c>, or <c>([DISTINCT|ALL] [arguments] [ORDER BY terms])</c>, then an optional <c>FILTER (WHERE ...)</c>.
/// A window function's <c>OVER</c> is left at the cursor for the SELECT parser, which refuses it.
/// </summary>
internal static class SqlFunctionCallParser
{
    /// <summary>Parses from the <c>(</c> at the cursor.</summary>
    /// <param name="parser">The expression parser.</param>
    /// <param name="name">The function's name.</param>
    /// <returns>The call.</returns>
    internal static SqlFunctionCallExpression Parse(SqlExpressionParser parser, string name)
    {
        SqlTokenCursor cursor = parser.Cursor;
        cursor.Advance();
        if (cursor.TryTakeSymbol("*"))
        {
            cursor.ExpectSymbol(")");
            return parser.Measure(new SqlFunctionCallExpression(name, false, true, [], [], ParseFilter(parser)));
        }

        bool isDistinct = cursor.TryTakeKeyword("DISTINCT");
        if (!isDistinct)
        {
            cursor.TryTakeKeyword("ALL");
        }

        SqlList<SqlExpression> arguments = cursor.IsSymbol(")") ? [] : parser.ParseExpressionList();
        SqlList<SqlOrderingTerm> orderBy = ParseOrderBy(parser);
        cursor.ExpectSymbol(")");
        return parser.Measure(new SqlFunctionCallExpression(name, isDistinct, false, arguments, orderBy, ParseFilter(parser)));
    }

    private static SqlList<SqlOrderingTerm> ParseOrderBy(SqlExpressionParser parser)
    {
        if (!parser.Cursor.TryTakeKeyword("ORDER"))
        {
            return [];
        }

        parser.Cursor.ExpectKeyword("BY");
        List<SqlOrderingTerm> terms = [parser.ParseOrderingTerm()];
        while (parser.Cursor.TryTakeSymbol(","))
        {
            terms.Add(parser.ParseOrderingTerm());
        }

        return new SqlList<SqlOrderingTerm>(terms);
    }

    /// <summary>
    /// <c>FILTER (WHERE condition)</c>. SQLite takes <c>FILTER</c> as this clause only when <c>(</c> follows it; otherwise
    /// it is a name, so <c>SELECT count(*) FILTER WHERE 1</c> names the column <c>FILTER</c> (observed).
    /// </summary>
    private static SqlExpression? ParseFilter(SqlExpressionParser parser)
    {
        SqlTokenCursor cursor = parser.Cursor;
        if (!cursor.IsKeyword("FILTER") || !SqlTokenCursor.IsSymbol(cursor.Peek(1), "("))
        {
            return null;
        }

        cursor.Advance();
        cursor.Advance();
        cursor.ExpectKeyword("WHERE");
        SqlExpression condition = parser.ParseExpression();
        cursor.ExpectSymbol(")");
        return condition;
    }
}
