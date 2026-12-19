using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Select;

/// <summary>
/// Parses one select core (sqlite.org <c>lang_select.html</c> section 2):
/// <c>SELECT [DISTINCT|ALL] columns [FROM sources] [WHERE expression] [GROUP BY expressions] [HAVING expression]</c>,
/// the clauses in that order. A <c>WINDOW</c> clause where it may stand is refused (<see cref="SqlSubsetRefusals"/>).
/// </summary>
internal static class SqlSelectCoreParser
{
    /// <summary>Parses the core from its <c>SELECT</c>, which must be the current token.</summary>
    /// <param name="expressions">The expression parser, on the shared cursor.</param>
    /// <returns>The core.</returns>
    /// <exception cref="SqlException">The core is malformed or uses a refused clause: SQLite's error text.</exception>
    internal static SqlSelectCore Parse(SqlExpressionParser expressions)
    {
        SqlTokenCursor cursor = expressions.Cursor;
        cursor.ExpectKeyword("SELECT");
        bool isDistinct = cursor.TryTakeKeyword("DISTINCT");
        if (!isDistinct)
        {
            cursor.TryTakeKeyword("ALL");
        }

        SqlList<SqlResultColumn> columns = SqlResultColumnParser.ParseList(expressions);
        SqlTableSource? from = cursor.TryTakeKeyword("FROM") ? SqlFromClauseParser.Parse(expressions) : null;
        SqlExpression? where = cursor.TryTakeKeyword("WHERE") ? expressions.ParseExpression() : null;
        SqlList<SqlExpression> groupBy = ParseGroupBy(expressions);
        SqlExpression? having = cursor.TryTakeKeyword("HAVING") ? expressions.ParseExpression() : null;
        if (SqlSubsetRefusals.IsWindowClause(cursor))
        {
            throw cursor.SyntaxError();
        }

        return new SqlSelectCore(isDistinct, columns, from, where, groupBy, having);
    }

    private static SqlList<SqlExpression> ParseGroupBy(SqlExpressionParser expressions)
    {
        if (!expressions.Cursor.TryTakeKeyword("GROUP"))
        {
            return [];
        }

        expressions.Cursor.ExpectKeyword("BY");
        return expressions.ParseExpressionList();
    }
}
