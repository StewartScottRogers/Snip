using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Select;

/// <summary>
/// Parses <c>VALUES (expressions), ...</c> (sqlite.org <c>lang_select.html</c> section 6). A row with another count of
/// values than the first is <c>all VALUES must have the same number of terms</c>, which SQLite raises once the token
/// after that row can follow it (<c>,</c>, <c>)</c>, <c>;</c>, the end, or a compound operator); before any other token
/// it is SQLite's syntax error at that token (observed: <c>VALUES (1),(1,2) WHERE</c> is <c>near "WHERE"</c>).
/// </summary>
internal static class SqlValuesParser
{
    private static readonly HashSet<string> FollowingKeywords = new(StringComparer.Ordinal) { "UNION", "INTERSECT", "EXCEPT" };

    private static readonly HashSet<string> FollowingSymbols = new(StringComparer.Ordinal) { ",", ")", ";" };

    /// <summary>Parses the rows from <c>VALUES</c>, which must be the current token.</summary>
    /// <param name="expressions">The expression parser, on the shared cursor.</param>
    /// <returns>The rows.</returns>
    /// <exception cref="SqlException">A row is malformed or of the wrong size: SQLite's error text.</exception>
    internal static SqlValuesBody Parse(SqlExpressionParser expressions)
    {
        SqlTokenCursor cursor = expressions.Cursor;
        cursor.ExpectKeyword("VALUES");
        List<SqlList<SqlExpression>> rows = [];
        do
        {
            SqlList<SqlExpression> row = ParseRow(expressions);
            if (rows.Count > 0 && row.Count != rows[0].Count)
            {
                throw CanFollow(cursor.Current) ? new SqlException("all VALUES must have the same number of terms") : cursor.SyntaxError();
            }

            rows.Add(row);
        }
        while (cursor.TryTakeSymbol(","));

        return new SqlValuesBody(new SqlList<SqlList<SqlExpression>>(rows));
    }

    private static SqlList<SqlExpression> ParseRow(SqlExpressionParser expressions)
    {
        expressions.Cursor.ExpectSymbol("(");
        SqlList<SqlExpression> row = expressions.ParseExpressionList();
        expressions.Cursor.ExpectSymbol(")");
        return row;
    }

    private static bool CanFollow(SqlToken token) => token.Kind switch
    {
        SqlTokenKind.EndOfInput => true,
        SqlTokenKind.Keyword => FollowingKeywords.Contains(token.Value),
        SqlTokenKind.Punctuation => FollowingSymbols.Contains(token.Text),
        _ => false,
    };
}
