using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Parsing.Statements;

/// <summary>
/// The value after a column's <c>DEFAULT</c> (sqlite.org <c>lang_createtable.html</c>, "The DEFAULT clause"): a
/// literal, a signed literal, or an expression in parentheses. It is not an ordinary expression, so
/// <c>DEFAULT 0 NOT NULL</c> is the default 0 and then the constraint NOT NULL, and <c>DEFAULT 1+2</c> is a syntax error
/// at <c>+</c> (observed). Observed beyond the page: a bare name is a default too, read as the string of its name
/// (<c>DEFAULT abc</c> and <c>DEFAULT "abc"</c> are <c>'abc'</c>), except unquoted <c>TRUE</c> and <c>FALSE</c>, any case,
/// which are the integers 1 and 0; a sign may precede a string, BLOB, NULL or CURRENT_* literal too, but not a name or
/// another sign.
/// </summary>
internal static class SqlDefaultValueParser
{
    private static readonly Dictionary<SqlTokenKind, SqlLiteralKind> LiteralTokens = new()
    {
        [SqlTokenKind.Integer] = SqlLiteralKind.Integer,
        [SqlTokenKind.Real] = SqlLiteralKind.Real,
        [SqlTokenKind.HexInteger] = SqlLiteralKind.HexInteger,
        [SqlTokenKind.String] = SqlLiteralKind.String,
        [SqlTokenKind.Blob] = SqlLiteralKind.Blob,
    };

    private static readonly Dictionary<string, SqlLiteralKind> LiteralKeywords = new(StringComparer.Ordinal)
    {
        ["NULL"] = SqlLiteralKind.Null,
        ["CURRENT_TIME"] = SqlLiteralKind.CurrentTime,
        ["CURRENT_DATE"] = SqlLiteralKind.CurrentDate,
        ["CURRENT_TIMESTAMP"] = SqlLiteralKind.CurrentTimestamp,
    };

    private static readonly Dictionary<string, SqlUnaryOperator> Signs = new(StringComparer.Ordinal)
    {
        ["+"] = SqlUnaryOperator.Positive,
        ["-"] = SqlUnaryOperator.Negate,
    };

    /// <summary>Parses the default value at the cursor, just after <c>DEFAULT</c>.</summary>
    /// <param name="parser">The statement parser.</param>
    /// <returns>The value's tree; a sign is a <see cref="SqlUnaryExpression"/> over the literal.</returns>
    /// <exception cref="SqlException">No default value is there: SQLite's syntax error at the token.</exception>
    internal static SqlExpression Parse(SqlStatementParser parser)
    {
        SqlTokenCursor cursor = parser.Cursor;
        if (cursor.IsSymbol("("))
        {
            return SqlStatementTerms.ParseParenthesized(parser);
        }

        SqlToken token = cursor.Current;
        if (token.Kind == SqlTokenKind.Operator && Signs.TryGetValue(token.Text, out SqlUnaryOperator sign))
        {
            cursor.Advance();
            return new SqlUnaryExpression(sign, TakeLiteral(cursor) ?? throw cursor.SyntaxError());
        }

        return TakeLiteral(cursor) ?? TakeName(cursor);
    }

    private static SqlLiteralExpression? TakeLiteral(SqlTokenCursor cursor)
    {
        SqlToken token = cursor.Current;
        bool isLiteral = LiteralTokens.TryGetValue(token.Kind, out SqlLiteralKind kind)
            || (token.Kind == SqlTokenKind.Keyword && LiteralKeywords.TryGetValue(token.Value, out kind));
        if (!isLiteral)
        {
            return null;
        }

        cursor.Advance();
        return new SqlLiteralExpression(kind, token.Value);
    }

    private static SqlLiteralExpression TakeName(SqlTokenCursor cursor)
    {
        SqlToken token = cursor.Current;
        string name = cursor.TakeName();
        if (token.Kind == SqlTokenKind.Identifier && string.Equals(token.Text, "TRUE", StringComparison.OrdinalIgnoreCase))
        {
            return new SqlLiteralExpression(SqlLiteralKind.Integer, "1");
        }

        return token.Kind == SqlTokenKind.Identifier && string.Equals(token.Text, "FALSE", StringComparison.OrdinalIgnoreCase)
            ? new SqlLiteralExpression(SqlLiteralKind.Integer, "0")
            : new SqlLiteralExpression(SqlLiteralKind.String, name);
    }
}
