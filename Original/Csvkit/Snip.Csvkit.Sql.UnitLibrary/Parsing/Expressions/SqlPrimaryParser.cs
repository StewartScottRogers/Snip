using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.Parsing.Expressions;

/// <summary>
/// Parses the operands that bind tightest (sqlite.org <c>lang_expr.html</c> section 1, "Syntax"): literals, parameters,
/// column references, function calls, parenthesized expressions, row values and subqueries, and the keyword forms
/// <c>CASE</c>, <c>CAST</c>, <c>EXISTS</c> and <c>RAISE</c>. Anything else is SQLite's syntax error at that token.
/// </summary>
internal sealed class SqlPrimaryParser(SqlExpressionParser parser)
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

    private readonly SqlKeywordExpressionParser keywordForms = new(parser);

    private SqlTokenCursor Cursor => parser.Cursor;

    /// <summary>True when the cursor is at the first keyword of a SELECT: <c>SELECT</c>, <c>VALUES</c> or <c>WITH</c>.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>Whether it is.</returns>
    internal static bool IsSelectStart(SqlTokenCursor cursor) =>
        cursor.IsKeyword("SELECT") || cursor.IsKeyword("VALUES") || cursor.IsKeyword("WITH");

    /// <summary>Parses the operand at the cursor.</summary>
    /// <returns>The operand.</returns>
    internal SqlExpression Parse()
    {
        SqlToken token = Cursor.Current;
        if (LiteralTokens.TryGetValue(token.Kind, out SqlLiteralKind literal))
        {
            Cursor.Advance();
            return new SqlLiteralExpression(literal, token.Value);
        }

        return token.Kind switch
        {
            SqlTokenKind.Parameter => ParseParameter(),
            SqlTokenKind.Keyword => ParseKeyword(token),
            _ when SqlTokenCursor.IsSymbol(token, "(") => ParseParenthesized(),
            _ => ParseName(),
        };
    }

    private SqlExpression ParseKeyword(SqlToken token)
    {
        if (LiteralKeywords.TryGetValue(token.Value, out SqlLiteralKind literal))
        {
            Cursor.Advance();
            return new SqlLiteralExpression(literal, token.Value);
        }

        return keywordForms.TryParse() ?? ParseName();
    }

    /// <summary>
    /// A parameter. <c>?NNN</c> must be between 1 and 32766, else <c>variable number must be between ?1 and ?32766</c>
    /// (observed; 32766 is SQLITE_MAX_VARIABLE_NUMBER's default, sqlite.org <c>limits.html</c> section 9). SQLite checks
    /// it once the next token is read, so an unrecognized token after it is reported first. In a trigger any parameter is
    /// <c>trigger cannot use variables</c> (observed).
    /// </summary>
    private SqlParameterExpression ParseParameter()
    {
        string name = Cursor.Advance().Value;
        _ = Cursor.Current;
        RequireNumberInRange(name);
        return Cursor.IsInTrigger ? throw new SqlException("trigger cannot use variables") : new SqlParameterExpression(name);
    }

    private static void RequireNumberInRange(string parameter)
    {
        bool isNumbered = parameter.Length > 1 && parameter[0] == '?';
        if (isNumbered && !(long.TryParse(parameter.AsSpan(1), out long number) && number is >= 1 and <= 32766))
        {
            throw new SqlException("variable number must be between ?1 and ?32766");
        }
    }

    /// <summary><c>(SELECT ...)</c> is a scalar subquery; <c>(a)</c> is <c>a</c>; <c>(a, b, ...)</c> is a row value.</summary>
    private SqlExpression ParseParenthesized()
    {
        Cursor.Advance();
        if (IsSelectStart(Cursor))
        {
            SqlSubqueryExpression subquery = new(parser.SelectParser.ParseSelect(Cursor));
            Cursor.ExpectSymbol(")");
            return parser.Measure(subquery);
        }

        SqlList<SqlExpression> values = parser.ParseExpressionList();
        Cursor.ExpectSymbol(")");
        return values.Count == 1 ? values[0] : parser.Measure(new SqlRowValueExpression(values));
    }

    /// <summary>A function call when <c>(</c> follows the name; otherwise a column, <c>table.column</c> or <c>schema.table.column</c>.</summary>
    private SqlExpression ParseName()
    {
        SqlToken first = Cursor.Current;
        string name = Cursor.TakeName();
        if (Cursor.IsSymbol("("))
        {
            return SqlFunctionCallParser.Parse(parser, name);
        }

        if (!Cursor.TryTakeSymbol("."))
        {
            return new SqlColumnExpression(null, null, name, first.Text.StartsWith('"'));
        }

        string second = Cursor.TakeName();
        return Cursor.TryTakeSymbol(".")
            ? new SqlColumnExpression(name, second, Cursor.TakeName(), false)
            : new SqlColumnExpression(null, name, second, false);
    }
}
