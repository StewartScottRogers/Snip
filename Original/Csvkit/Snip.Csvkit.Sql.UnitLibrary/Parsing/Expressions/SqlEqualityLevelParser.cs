using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.Parsing.Expressions;

/// <summary>
/// The equality level of sqlite.org <c>lang_expr.html</c> section 2, whose operators share one precedence and associate
/// to the left: <c>= == &lt;&gt; !=</c>, <c>IS [NOT] [DISTINCT FROM]</c>, <c>[NOT] BETWEEN</c>, <c>[NOT] IN</c>,
/// <c>[NOT] LIKE GLOB REGEXP MATCH</c> with an optional <c>ESCAPE</c>, and postfix <c>ISNULL</c>, <c>NOTNULL</c> and
/// <c>NOT NULL</c>, which become <c>IS NULL</c> and <c>IS NOT NULL</c>.
/// </summary>
internal sealed class SqlEqualityLevelParser(SqlExpressionParser parser)
{
    private static readonly Dictionary<string, SqlBinaryOperator> EqualityOperators = new(StringComparer.Ordinal)
    {
        ["="] = SqlBinaryOperator.Equal,
        ["=="] = SqlBinaryOperator.Equal,
        ["<>"] = SqlBinaryOperator.NotEqual,
        ["!="] = SqlBinaryOperator.NotEqual,
    };

    private static readonly Dictionary<string, SqlPatternOperator> PatternOperators = new(StringComparer.Ordinal)
    {
        ["LIKE"] = SqlPatternOperator.Like,
        ["GLOB"] = SqlPatternOperator.Glob,
        ["REGEXP"] = SqlPatternOperator.Regexp,
        ["MATCH"] = SqlPatternOperator.Match,
    };

    private static readonly SqlLiteralExpression Null = new(SqlLiteralKind.Null, "NULL");

    private SqlTokenCursor Cursor => parser.Cursor;

    /// <summary>Parses a comparison-level operand followed by any number of equality-level operators.</summary>
    /// <returns>The expression.</returns>
    internal SqlExpression Parse()
    {
        SqlExpression expression = parser.ParseComparison();
        while (TryParseOperator(expression) is { } extended)
        {
            expression = extended;
        }

        return expression;
    }

    /// <summary>Applies the equality-level operator at the cursor to <paramref name="left"/>, or gives null when there is none.</summary>
    private SqlExpression? TryParseOperator(SqlExpression left)
    {
        SqlToken token = Cursor.Current;
        if (token.Kind == SqlTokenKind.Operator && EqualityOperators.TryGetValue(token.Text, out SqlBinaryOperator equality))
        {
            Cursor.Advance();
            return parser.Measure(new SqlBinaryExpression(equality, left, parser.ParseComparison()));
        }

        return token.Kind == SqlTokenKind.Keyword ? TryParseKeywordOperator(token.Value, left) : null;
    }

    private SqlExpression? TryParseKeywordOperator(string keyword, SqlExpression left)
    {
        return keyword switch
        {
            "IS" => ParseIs(left),
            "ISNULL" => TakePostfixNullTest(SqlBinaryOperator.Is, left),
            "NOTNULL" => TakePostfixNullTest(SqlBinaryOperator.IsNot, left),
            "NOT" => ParseNegated(left),
            _ => TryParseTest(left, isNegated: false),
        };
    }

    /// <summary><c>IS</c> is <c>IS NOT DISTINCT FROM</c>; <c>IS NOT</c> is <c>IS DISTINCT FROM</c> (<c>lang_expr.html</c> section 2).</summary>
    private SqlExpression ParseIs(SqlExpression left)
    {
        Cursor.Advance();
        bool isNot = Cursor.TryTakeKeyword("NOT");
        bool isDistinct = Cursor.TryTakeKeyword("DISTINCT");
        if (isDistinct)
        {
            Cursor.ExpectKeyword("FROM");
        }

        SqlBinaryOperator binary = isNot == isDistinct ? SqlBinaryOperator.Is : SqlBinaryOperator.IsNot;
        return parser.Measure(new SqlBinaryExpression(binary, left, parser.ParseComparison()));
    }

    private SqlExpression TakePostfixNullTest(SqlBinaryOperator binary, SqlExpression left)
    {
        Cursor.Advance();
        return parser.Measure(new SqlBinaryExpression(binary, left, Null));
    }

    /// <summary>After an operand, <c>NOT</c> must be followed by <c>NULL</c>, <c>BETWEEN</c>, <c>IN</c> or a pattern operator.</summary>
    private SqlExpression ParseNegated(SqlExpression left)
    {
        Cursor.Advance();
        if (Cursor.TryTakeKeyword("NULL"))
        {
            return parser.Measure(new SqlBinaryExpression(SqlBinaryOperator.IsNot, left, Null));
        }

        return TryParseTest(left, isNegated: true) ?? throw Cursor.SyntaxError();
    }

    private SqlExpression? TryParseTest(SqlExpression left, bool isNegated)
    {
        if (Cursor.Current.Kind != SqlTokenKind.Keyword)
        {
            return null;
        }

        string keyword = Cursor.Current.Value;
        if (keyword == "BETWEEN")
        {
            return ParseBetween(left, isNegated);
        }

        if (keyword == "IN")
        {
            return SqlInParser.Parse(parser, left, isNegated);
        }

        return PatternOperators.TryGetValue(keyword, out SqlPatternOperator pattern) ? ParsePattern(pattern, left, isNegated) : null;
    }

    /// <summary>
    /// The lower bound is the equality level, so it ends at the <c>AND</c>; the upper bound is the comparison level, so
    /// <c>x BETWEEN 1 AND 2 = 1</c> compares the BETWEEN's result.
    /// </summary>
    private SqlBetweenExpression ParseBetween(SqlExpression left, bool isNegated)
    {
        Cursor.Advance();
        SqlExpression lower = ParseLowerBound();
        Cursor.ExpectKeyword("AND");
        return parser.Measure(new SqlBetweenExpression(left, isNegated, lower, parser.ParseComparison()));
    }

    /// <summary>
    /// An <c>OR</c> after the lower bound makes SQLite read the bound as an OR expression, which takes every later
    /// <c>AND</c> as its own and leaves none for the BETWEEN: the syntax error falls on the first token after it
    /// (observed: <c>SELECT 1 WHERE 1 BETWEEN 1 OR 2;</c> is <c>near ";": syntax error</c>).
    /// </summary>
    private SqlExpression ParseLowerBound()
    {
        SqlExpression lower = parser.ParseEquality();
        if (!Cursor.IsKeyword("OR"))
        {
            return lower;
        }

        while (Cursor.TryTakeKeyword("OR") || Cursor.TryTakeKeyword("AND"))
        {
            parser.ParseEquality();
        }

        throw Cursor.SyntaxError();
    }

    /// <summary>
    /// The pattern and the <c>ESCAPE</c> expression are each the comparison level: <c>'a' LIKE 'a' ESCAPE 'x' || 'y'</c>
    /// fails with <c>ESCAPE expression must be a single character</c> in the pinned sqlite3 3.50.4 shell (observed), so the
    /// ESCAPE takes <c>'x' || 'y'</c>; an <c>=</c> after it ends it.
    /// </summary>
    private SqlPatternExpression ParsePattern(SqlPatternOperator pattern, SqlExpression left, bool isNegated)
    {
        Cursor.Advance();
        SqlExpression right = parser.ParseComparison();
        SqlExpression? escape = Cursor.TryTakeKeyword("ESCAPE") ? parser.ParseComparison() : null;
        return parser.Measure(new SqlPatternExpression(pattern, isNegated, left, right, escape));
    }
}
